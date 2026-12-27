using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BlacktsuLauncher
{
    static class Tests
    {
        static int checks;
        static void Check(bool success, string label)
        {
            if (!success) throw new Exception(label);
            checks++;
        }
        [DllImport("user32.dll")] static extern int GetKeyboardLayoutList(int count, [Out] IntPtr[] layouts);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]
        static extern int ToUnicodeEx(uint vk, uint scan, byte[] keys, System.Text.StringBuilder result, int length, uint flags, IntPtr layout);
        static char Character(uint scan,IntPtr layout)
        {
            var result=new System.Text.StringBuilder(8);
            uint vk=Win.MapVirtualKeyExW(scan,1,layout);
            int n=ToUnicodeEx(vk,scan,new byte[256],result,result.Capacity,4,layout);
            return n==1 ? result[0] : '?';
        }

        static void TestMapping()
        {
            Check(Marshal.SizeOf(typeof(Win.Input))==40 && Marshal.SizeOf(typeof(State))==16,"Native structures");
            int[] codes=Mapping.Codes(false,c=>c);
            int[] expected={328,336,331,333,3,2,0,0,15,28,0,0,75,76,74,73,65536,131072,90,81,83,68};
            for (int i=0;i<22;i++)
            {
                Check(codes[i]==expected[i],"Code "+i);
                if (i<16) Check(Mapping.Active(new State {Buttons=(ushort)(1<<i)},20,30)==(codes[i]==0?0:1<<i),"Button "+i);
                if (i<4) Check(Win.MakeInput(codes[i],true).payload.key.flags==9 &&
                    Win.MakeInput(codes[i],false).payload.key.flags==11,"Arrow flags");
            }
            Check(Win.MakeInput(0x25,true).payload.key.flags==8 && Win.MakeInput(0x25,false).payload.key.flags==10,"Keyboard flags");
            Check(Win.MakeInput(65536,true).payload.mouse.flags==2 && Win.MakeInput(65536,false).payload.mouse.flags==4 &&
                  Win.MakeInput(131072,true).payload.mouse.flags==8 && Win.MakeInput(131072,false).payload.mouse.flags==16,"Mouse flags");
            Check(Mapping.Active(new State { X=6500, LT=76, RT=76, RightX=32000, RightY=32000 },20,30)==0,"Neutral");
            Check(Mapping.Active(new State { X=6600, LT=77, RT=77 },20,30)==(1<<21|1<<17|1<<16),"Threshold");
            Check(Mapping.Active(new State(),0,0)==0 && Mapping.Active(new State { RT=255 },20,100)==(1<<16),"Trigger limits");
            foreach (short x in new short[]{-9000,9000})
                foreach(short y in new short[]{-9000,9000})
                    Check(Mapping.Active(new State{X=x,Y=y},20,30)==((1<<(x<0?19:21))|(1<<(y<0?20:18))),"Diagonal");
            int[] wasd=Mapping.Codes(true,c=>c);
            Check(wasd[18]=='W' && wasd[19]=='A',"WASD");
            Check(Mapping.Active(new State {RightX = 18000, RightY = 18000},20,30,true)
                  == ((1 << 22) | (1 << 25)), "Right stick diagonal");
            IntPtr layoutNow = Win.GetKeyboardLayout(0);
            Check(PadBinding.Scan("none",layoutNow)==0 && PadBinding.Scan("Left",layoutNow)==0x14B &&
                  PadBinding.Scan("&",layoutNow)==2 && PadBinding.Scan("é",layoutNow)==3 &&
                  PadBinding.Scan("Mouse5",layoutNow)==0x50000, "Editable binding codes");
            var log=new List<string>();
            var sink=new Output((key,down)=>{log.Add(key+(down?"+":"-")); return true;});
            sink.Sync(1<<12|1<<16,codes);
            sink.Sync(1<<12|1<<16,codes);
            Check(log.Count==2,"No repeated downs");
            sink.Sync(1<<12,codes);
            Check(log.Count==3 && log.Contains("65536-"),"Mouse up");
            sink.Clear(); sink.Clear();
            Check(log.Count==4 && log.Contains("75-"),"Keyboard up");
            bool fail=false;
            sink=new Output((key,down)=>!fail);
            sink.Sync(1<<12,codes); fail=true;
            Check(!sink.Clear(),"Failed key up");
            fail=false; Check(sink.Clear(),"Retry key up");

            var layouts=new IntPtr[GetKeyboardLayoutList(0,null)];
            GetKeyboardLayoutList(layouts.Length,layouts);
            foreach (var layout in layouts)
            {
                int lang=(int)(layout.ToInt64()&65535);
                if (lang!=0x40c && lang!=0x409) continue;
                foreach (char c in "ZQWASDJKLI")
                {
                    uint scan=Win.MapVirtualKeyExW(c,0,layout);
                    Check(scan!=0 && Win.MapVirtualKeyExW(scan,1,layout)==c,"Round trip "+c);
                    Check(Character(scan,layout)==Char.ToLowerInvariant(c),"Windows character "+c);
                }
                string top = ""+Character(2,layout)+Character(3,layout);
                Console.WriteLine("View/Menu: "+top);
                if (layout.ToInt64()==0x40c040c) Check(top=="&é","French top row");
                if (layout.ToInt64()==0x4090409) Check(top=="12","US top row");
                Console.WriteLine("OK Windows HKL {0:X} Z={1:X} W={2:X} Q={3:X} A={4:X}",layout.ToInt64(),
                    Win.MapVirtualKeyExW('Z',0,layout), Win.MapVirtualKeyExW('W',0,layout),
                    Win.MapVirtualKeyExW('Q',0,layout), Win.MapVirtualKeyExW('A',0,layout));
            }
            using (var pad=new Xbox())
            {
                System.Threading.Thread.Sleep(450);
                Console.WriteLine("XInput slot: "+pad.Slot+" "+pad.Error);
                Check(pad.Error==null,"XInput");
            }
        }

        static void TestSettings()
        {
            var o=Options.Load();
            Check(!o.Enabled && o.DeadZone==20 && o.Threshold==30 && !o.Wasd && o.Mvfg,"Defaults");
            o.DeadZone=42; o.Threshold=25; o.Wasd=true; o.Enabled=true; o.Resolution="1600x900"; o.Mvfg=false; o.Save();
            o=Options.Load();
            Check(o.DeadZone==42 && o.Threshold==25 && o.Wasd && o.Enabled && o.Resolution=="1600x900" && !o.Mvfg,"Persistence");
            var ini=new Ini("sample.ini","picture");
            File.WriteAllText("sample.ini","[picture]\r\n; comment\r\nA = Shift, Enter  # notes\r\nOther=1\r\n[other]\r\n");
            Check(ini.Get("A","")=="Shift, Enter","Read multiple bindings");
            ini.Set("A","J"); ini.Set("B","K");
            Check(File.ReadAllText("sample.ini")=="[picture]\r\nB = K\r\n; comment\r\nA = J  # notes\r\nOther=1\r\n[other]\r\n","Preserve INI");
            Check(File.Exists("sample.ini.avant-lanceur"),"Backup");
            string game=Path.GetFullPath(Game.Filename);
            File.WriteAllText(game,"");
            Game.Save(game);
            Check(Game.Load()==game && Game.Valid(Game.Load()),"Save path");
            Game.Save("");
            Check(Game.Load()=="" && !Game.Valid(Game.Load()),"Forget path");
            Game.Save(game);
        }

        static void TestUi(string output)
        {
            string source = Path.Combine(output,@"..\bindings.ini");
            if (File.Exists(source)) File.Copy(source,"bindings.ini");
            string config = @"data\7952987A\settings.ini";
            source = Path.Combine(output,"..",config);
            if (File.Exists(source)) {
                Directory.CreateDirectory(Path.GetDirectoryName(config));
                File.Copy(source,config);
            }
            var app=new Application();
            var ui=new Launcher(null);
            var input=(TextBox)ui.Window.FindName("GamePath");
            string game=input.Text;
            ((Button)ui.Window.FindName("Forget")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(input.Text=="" && Game.Load()=="","Forget via UI");
            input.Text=game;
            ((Button)ui.Window.FindName("Keep")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(Game.Load()==game && game.Length>0,"Save via UI");
            ((Button)ui.Window.FindName("Az")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(!Options.Load().Wasd,"ZQSD via UI");
            ((Button)ui.Window.FindName("Us")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(Options.Load().Wasd,"WASD via UI");
            var bindings = new Ini("bindings.ini", "");
            Check(bindings.Get(PadBinding.IniKey(18),"")=="W" &&
                  bindings.Get(PadBinding.IniKey(19),"")=="A" &&
                  bindings.Get("MoveUp","")=="W", "Xbox preset saved separately");
            var view=(FrameworkElement)ui.Window.Content;
            for (int i=0;i<4;i++)
            {
                ui.Select(i);
                view.Measure(new Size(1000,680));
                view.Arrange(new Rect(0,0,1000,680));
                view.UpdateLayout();
                Check(((TextBlock)ui.Window.FindName("TitlePage")).Text.Length>0,"Title");
                var bitmap=new RenderTargetBitmap(1000,680,96,96,PixelFormats.Pbgra32);
                var drawing=new DrawingVisual();
                using (var dc=drawing.RenderOpen()) dc.DrawRectangle(ui.Window.Background,null,new Rect(0,0,1000,680));
                bitmap.Render(drawing); bitmap.Render(view);
                var encoder=new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bitmap));
                using (var stream=File.Create(Path.Combine(output,"test-"+i+".png"))) encoder.Save(stream);
            }
            var video=(StackPanel)ui.Window.FindName("Video");
            var screen=(StackPanel)((Border)video.Children[0]).Child;
            var fg=(ComboBox)((DockPanel)screen.Children[4]).Children[0];
            fg.SelectedIndex=1;
            Check(Options.Load().Mvfg,"MVFG on");
            fg.SelectedIndex=0;
            Check(!Options.Load().Mvfg,"MVFG off");
            for(int tier=3;tier>=0;tier--) {
                screen=(StackPanel)((Border)video.Children[0]).Child;
                var button=(Button)((WrapPanel)screen.Children[1]).Children[tier];
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(new Ini(config,"picture").Get("upscaler_mode","")==new[]{"default","0.4","performance","quality"}[tier],"FSR profile");
                Check(new Ini(config,"untested").Get("water_quality","")==new[]{"default","low","medium","high"}[tier],"Water profile");
                Check(!Options.Load().Mvfg,"Keep FG choice");
            }
            ui.Window.Close();
            app.Shutdown();
        }

        [STAThread] public static int Main()
        {
            string root=Directory.GetCurrentDirectory();
            string temp=Path.Combine(Path.GetTempPath(),"Blacktsu-tests-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            try
            {
                Directory.SetCurrentDirectory(temp);
                TestMapping();
                TestSettings();
                TestUi(root);
                Console.WriteLine("OK: "+checks+" checks");
                return 0;
            }
            catch(Exception e) { Console.WriteLine(e); return 1; }
            finally
            {
                Directory.SetCurrentDirectory(root);
                Directory.Delete(temp,true);
            }
        }
    }
}
