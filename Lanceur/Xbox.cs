using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace BlacktsuLauncher
{
    [StructLayout(LayoutKind.Sequential)]
    struct State
    {
        public uint Packet;
        public ushort Buttons;
        public byte LT, RT;
        public short X, Y, RightX, RightY;
    }

    static class Mapping
    {
        public const int LeftClick = 0x10000, RightClick = 0x20000;
        // Bits 0..15 are XInput button masks. The high bits represent the triggers and stick.
        public static int Active(State s, int deadZone, int threshold, bool rightStick = false)
        {
            int mask = s.Buttons & 0xF33F;
            if (s.RT > 0 && s.RT * 100 >= 255 * threshold) mask |= 1 << 16;
            if (s.LT > 0 && s.LT * 100 >= 255 * threshold) mask |= 1 << 17;
            mask |= Stick(s.X, s.Y, deadZone, 18);
            if (rightStick) mask |= Stick(s.RightX, s.RightY, deadZone, 22);
            return mask;
        }
        static int Stick(double x, double y, int deadZone, int start)
        {
            int mask = 0;
            double radius = Math.Sqrt(x * x + y * y);
            // Eight sectors of 45 degrees outside a circular dead zone.
            if (radius > 32767 * deadZone / 100.0)
            {
                double edge = radius * 0.382683432365;
                if (y >= edge) mask |= 1 << (start + 0);
                if (x <= -edge) mask |= 1 << (start + 1);
                if (y <= -edge) mask |= 1 << (start + 2);
                if (x >= edge) mask |= 1 << (start + 3);
            }
            return mask;
        }

        public static int[] Codes(bool wasd, Func<char,int> letter)
        {
            return new [] {
                0x148,0x150,0x14B,0x14D, // Up, Down, Left, Right (0x100 = extended)
                0x03,0x02,0,0,          // Menu, View, L3, R3
                0x0F,0x1C,0,0,          // LB, RB
                letter('K'),letter('L'),letter('J'),letter('I'),
                LeftClick,RightClick,
                letter(wasd ? 'W' : 'Z'),letter(wasd ? 'A' : 'Q'),letter('S'),letter('D')
            };
        }
    }

    sealed class Output
    {
        readonly Func<int,bool,bool> send;
        readonly HashSet<int> held = new HashSet<int>();
        readonly HashSet<int> wanted = new HashSet<int>();
        readonly List<int> release = new List<int>();
        public Output(Func<int,bool,bool> write) { send = write; }
        public bool Sync(int mask, int[] codes)
        {
            wanted.Clear();
            if (codes != null)
                for (int i = 0; i < codes.Length; i++)
                    if ((mask & (1 << i)) != 0 && codes[i] != 0) wanted.Add(codes[i]);
            release.Clear();
            foreach (int code in held) if (!wanted.Contains(code)) release.Add(code);
            foreach (int code in release)
                if (send(code, false)) held.Remove(code);
            // Retry failed releases before allowing any new key presses.
            if (!held.IsSubsetOf(wanted)) return false;
            foreach (int code in wanted)
                if (!held.Contains(code) && send(code, true)) held.Add(code);
            return held.Count == wanted.Count;
        }
        public bool Clear() { return Sync(0, null); }
    }

    static class Win
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct Mouse { public int x, y; public uint data, flags, time; public UIntPtr extra; }
        [StructLayout(LayoutKind.Sequential)]
        public struct Keyboard { public ushort vk, scan; public uint flags, time; public UIntPtr extra; }
        [StructLayout(LayoutKind.Explicit)]
        public struct Payload
        {
            [FieldOffset(0)] public Mouse mouse;
            [FieldOffset(0)] public Keyboard key;
        }
        [StructLayout(LayoutKind.Sequential)]
        public struct Input { public uint type; public Payload payload; }

        [DllImport("user32.dll", SetLastError=true)]
        static extern uint SendInput(uint count, ref Input input, int size);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
        [DllImport("user32.dll")] public static extern IntPtr GetKeyboardLayout(uint thread);
        [DllImport("user32.dll")] public static extern uint MapVirtualKeyExW(uint key, uint mode, IntPtr layout);
        [DllImport("xinput1_4.dll",EntryPoint="XInputGetState")]
        static extern uint Read14(uint index, out State state);
        [DllImport("xinput9_1_0.dll",EntryPoint="XInputGetState")]
        static extern uint Read91(uint index, out State state);
        static bool legacy;
        public static bool Read(int slot, out State state)
        {
            if (!legacy)
            {
                try { return Read14((uint)slot, out state) == 0; }
                catch (DllNotFoundException) { legacy = true; }
                catch (EntryPointNotFoundException) { legacy = true; }
            }
            return Read91((uint)slot, out state) == 0;
        }
        public static Input MakeInput(int code, bool down)
        {
            Input input = new Input();
            if (code >= Mapping.LeftClick)
                {
                if (code == Mapping.LeftClick) input.payload.mouse.flags = down ? 2u : 4u;
                else if (code == Mapping.RightClick) input.payload.mouse.flags = down ? 8u : 16u;
                else if (code == 0x30000) input.payload.mouse.flags = down ? 32u : 64u;
                else {
                    input.payload.mouse.flags = down ? 128u : 256u;
                    input.payload.mouse.data = code == 0x40000 ? 1u : 2u;
                }
            }
            else
            {
                input.type = 1;
                input.payload.key.scan = (ushort)(code & 255);
                input.payload.key.flags = 8u | (down ? 0u : 2u) | ((code & 256) == 0 ? 0u : 1u);
            }
            return input;
        }
        public static bool Send(int code, bool down)
        {
            Input input = MakeInput(code, down);
            return SendInput(1, ref input, Marshal.SizeOf(typeof(Input))) == 1;
        }
    }

    sealed class Xbox : IDisposable
    {
        sealed class Profile
        {
            public bool Enabled, Wasd, OtherApps;
            public int Zone, Threshold, Generation;
            public string[] Values;
        }
        readonly AutoResetEvent wake = new AutoResetEvent(false);
        readonly Thread thread;
        readonly Output output = new Output(Win.Send);
        readonly int ownPid = Process.GetCurrentProcess().Id;
        volatile bool stop;
        volatile Profile settings = new Profile();
        public volatile int Slot = -1, Active;
        public volatile string Error;
        public Xbox()
        {
            thread = new Thread(Poll) { IsBackground = true, Name = "XInput" };
            thread.Start();
        }
        public void Set(Options o, string[] values)
        {
            Profile old = settings;
            bool reset = old.Enabled != o.Enabled || old.Wasd != o.Wasd || old.OtherApps != o.OtherApps || old.Values != values;
            settings = new Profile { Enabled=o.Enabled, Wasd=o.Wasd, OtherApps=o.OtherApps,
                Values=values, Zone=o.DeadZone, Threshold=o.Threshold, Generation=old.Generation + (reset ? 1 : 0) };
            wake.Set();
        }

        static bool IsGame(uint pid)
        {
            try
            {
                using (Process p = Process.GetProcessById((int)pid))
                    return String.Equals(p.ProcessName, "Blacktsu", StringComparison.OrdinalIgnoreCase);
            }
            catch (ArgumentException) { return false; }
            catch (InvalidOperationException) { return false; }
            catch (System.ComponentModel.Win32Exception) { return false; }
        }
        void Poll()
        {
            int generation = -1;
            uint lastPid = 0;
            IntPtr lastLayout = IntPtr.Zero, lastWindow = IntPtr.Zero;
            int[] codes = null;
            bool game = false;
            try
            {
                while (!stop)
                {
                    Profile p = settings;
                    State state = new State();
                    int slot = Slot;
                    if (slot >= 0 && !Win.Read(slot, out state)) slot = -1;
                    if (slot < 0 && Slot < 0)
                        for (int i=0; i<4; i++) if (Win.Read(i, out state)) { slot=i; break; }
                    Slot = slot;
                    Active = slot < 0 ? 0 : Mapping.Active(state, p.Zone, p.Threshold, true);
                    IntPtr window = Win.GetForegroundWindow();
                    uint pid;
                    uint tid = Win.GetWindowThreadProcessId(window, out pid);
                    IntPtr layout = Win.GetKeyboardLayout(tid);
                    bool changed = window != lastWindow || pid != lastPid || generation != p.Generation || layout != lastLayout;
                    if (changed)
                    {
                        game = pid != 0 && IsGame(pid);
                        codes = p.Values == null ? null : Array.ConvertAll(p.Values, value => PadBinding.Scan(value, layout));
                    }
                    bool allowed = slot >= 0 && p.Enabled && pid != 0 && pid != ownPid && (p.OtherApps || game);
                    bool ok = changed || !allowed ? output.Clear() : output.Sync(Active, codes);
                    Error = ok ? null : "Windows bloque l’envoi des commandes.";
                    if (ok)
                    {
                        lastWindow = window; lastPid = pid; lastLayout = layout; generation = p.Generation;
                    }
                    wake.WaitOne(slot < 0 ? 350 : 8);
                }
            }
            catch (Exception ex) { Error = "XInput indisponible • " + ex.Message; Slot = -1; Active = 0; }
            finally
            {
                for (int n=0; n<5 && !output.Clear(); n++) Thread.Sleep(10);
            }
        }
        public void Dispose()
        {
            stop = true;
            wake.Set();
            thread.Join();
            wake.Dispose();
        }
    }
}
