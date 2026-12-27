using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Windows.Threading;
using Microsoft.Win32;

namespace BlacktsuLauncher
{
    sealed partial class Launcher
    {
        public readonly Window Window;
        readonly Options options = Options.Load();
        readonly Xbox xbox;
        readonly DispatcherTimer timer = new DispatcherTimer();
        readonly Button[] nav = new Button[4];
        readonly string[] pages = { "Launch", "Keys", "Pad", "Video" };
        readonly string[] names = { "Lancer", "Clavier et souris", "Manette", "Terminal GPU" };
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool RegisterHotKey(IntPtr hwnd,int id,uint modifiers,uint key);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool UnregisterHotKey(IntPtr hwnd,int id);
        System.Windows.Interop.HwndSource source;
        IntPtr MenuMessage(IntPtr hwnd,int msg,IntPtr id,IntPtr data,ref bool handled)
        {
            if (msg==0x312 && id.ToInt32()==81 && running!=null && Window.IsEnabled) {
                handled=true;
                if (Window.IsActive) Window.WindowState=WindowState.Minimized;
                else {
                    if (Panel("Launch").IsVisible) Select(3);
                    Window.WindowState=WindowState.Normal;
                    Window.Activate();
                }
            }
            return IntPtr.Zero;
        }
        static readonly Brush Red = ColorOf("#DE3045"), Muted = ColorOf("#AFB1BF"), Dark = ColorOf("#2C2F3A");
        string saved;
        Process running;

        static Brush ColorOf(string hex) { return (Brush)new BrushConverter().ConvertFromString(hex); }
        static Stream Resource(string name) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(name); }
        T Find<T>(string name) where T : class { return (T)Window.FindName(name); }
        Button Btn(string name) { return Find<Button>(name); }
        TextBlock Text(string name) { return Find<TextBlock>(name); }
        StackPanel Panel(string name) { return Find<StackPanel>(name); }
        TextBox PathBox { get { return Find<TextBox>("GamePath"); } }

        [STAThread]
        public static void Main()
        {
            Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);
            bool first;
            using (var mutex = new Mutex(true, @"Local\BlacktsuLauncher_1", out first))
            {
                if (!first) { MessageBox.Show("Le lanceur est déjà ouvert.", "Blacktsu"); return; }
                try
                {
                    var app = new Application();
                    using (var pad = new Xbox())
                    {
                        var ui = new Launcher(pad);
                        app.Run(ui.Window);
                    }
                }
                catch (Exception ex) { MessageBox.Show(ex.GetBaseException().Message, "Blacktsu"); }
            }
        }

        public Launcher(Xbox pad)
        {
            xbox = pad;
            using (Stream stream = Resource("Fenetre.xaml")) Window = (Window)XamlReader.Load(stream);
            Window.Width = Math.Min(Window.Width, SystemParameters.WorkArea.Width);
            Window.Height = Math.Min(Window.Height, SystemParameters.WorkArea.Height);
            for (int i=0; i<nav.Length; i++)
            {
                int page = i;
                nav[i] = new Button { Style=(Style)Window.Resources["Nav"], Content=names[i] };
                nav[i].Click += delegate { Select(page); };
                Panel("Menu").Children.Add(nav[i]);
            }
            Btn("Browse").Click += delegate { Guard(Browse); };
            Btn("Keep").Click += delegate { Guard(SavePath); };
            Btn("Forget").Click += delegate { Guard(delegate { PathBox.Text = ""; SavePath(); }); };
            PathBox.KeyDown += (s,e) => { if (e.Key == Key.Enter) { e.Handled=true; Guard(SavePath); } };
            PathBox.TextChanged += delegate { RefreshLaunch(); };
            Btn("Play").Click += delegate { Guard(Play); };
            Window.Activated += delegate {
                if (PathBox.Text == saved) Guard(LoadPath);
            };
            Window.Closing += (sender,e) => {
                if (TypedPath == saved) return;
                var answer = MessageBox.Show(Window, "Enregistrer la modification du chemin avant de fermer ?",
                    "Blacktsu", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
                if (answer == MessageBoxResult.Yes) Guard(SavePath);
                e.Cancel = answer != MessageBoxResult.No && TypedPath != saved;
            };
            LoadPath();
            BuildKeys();
            BuildPad();
            BuildVideo();
            Select(0);
            timer.Interval = TimeSpan.FromMilliseconds(60);
            timer.Tick += delegate { UpdatePad(); };
            Window.Closed += delegate { timer.Stop(); };
            if (pad != null) { pad.Set(options, padValues); timer.Start(); }
        }

        public void Select(int index)
        {
            for (int i=0; i<nav.Length; i++)
            {
                nav[i].Background = i == index ? Red : Brushes.Transparent;
                nav[i].Foreground = i == index ? Brushes.White : Muted;
                Panel(pages[i]).Visibility = i == index ? Visibility.Visible : Visibility.Collapsed;
            }
            Text("TitlePage").Text = names[index];
            Find<ScrollViewer>("Scroll").ScrollToHome();
            if (index == 2) RefreshMode();
            if (index == 0) RefreshLaunch();
        }

        void Guard(Action action)
        {
            try { action(); }
            catch (Exception ex)
            {
                Text("Status").Text = "Opération interrompue";
                MessageBox.Show(Window, ex.GetBaseException().Message, "Blacktsu", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        void Save()
        {
            if (xbox != null) xbox.Set(options, padValues);
            options.Save();
            Text("Status").Text = "Réglages enregistrés";
            RefreshLaunch();
        }
        void LoadPath()
        {
            saved = Game.Load();
            PathBox.Text = saved;
            RefreshLaunch();
        }
        string TypedPath { get { return PathBox.Text.Trim().Trim('"'); } }
        void SavePath()
        {
            Game.Save(TypedPath);
            LoadPath();
            Text("Status").Text = saved.Length == 0 ? "Chemin oublié" : "Chemin enregistré";
        }
        void Browse()
        {
            var dialog = new OpenFileDialog { Title="Choisir le jeu", Filter="Exécutable du jeu|game_scarlett_master.exe", CheckFileExists=true, RestoreDirectory=true };
            if (Game.Valid(saved)) dialog.InitialDirectory = Path.GetDirectoryName(saved);
            if (dialog.ShowDialog(Window) == true)
            {
                PathBox.Text = dialog.FileName;
                SavePath();
            }
        }
        void RefreshLaunch()
        {
            bool valid = Game.Valid(TypedPath);
            bool dirty = TypedPath != saved;
            Text("Ready").Text = running != null ? "Jeu en cours" : valid ? "Prêt à jouer" : "Choisir le jeu";
            Text("Summary").Text = options.Resolution.Replace("x", " × ") + (options.Mvfg ? "    /    MVFG 2×" : "    /    Sans MVFG");
            Text("PathHint").Text = dirty ? "Chemin modifié. Cliquez sur Enregistrer ou appuyez sur Entrée." :
                valid ? "Chemin mémorisé • Jouer.cmd ouvre ce menu." :
                (saved.Length == 0 ? "Aucun chemin enregistré." : "Fichier introuvable.") + " Jouer.cmd demandera le chemin.";
            Btn("Forget").IsEnabled = saved.Length > 0 || TypedPath.Length > 0;
            Btn("Keep").IsEnabled = dirty;
            Btn("Play").IsEnabled = running == null;
            Btn("Play").Content = running != null ? "En cours…" : valid ? "▶    Jouer" : "Parcourir…";
        }
        void Play()
        {
            if (running != null) return;
            if (!Game.Valid(TypedPath)) { Browse(); return; }
            if (TypedPath != saved || Game.Load() != saved) SavePath();
            if (!File.Exists("Jouer.cmd") || !File.Exists("Blacktsu.exe"))
                throw new IOException("Placez le lanceur à côté de Jouer.cmd et Blacktsu.exe.");
            if (Process.GetProcessesByName("Blacktsu").Length > 0)
                throw new InvalidOperationException("Blacktsu est déjà ouvert.");
            var info = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"cmd.exe"), "/d /c Jouer.cmd --direct") {
                WorkingDirectory=Environment.CurrentDirectory, UseShellExecute=false, CreateNoWindow=true, RedirectStandardInput=true
            };
            var proc = new Process { StartInfo=info, EnableRaisingEvents=true };
            proc.Exited += delegate {
                Window.Dispatcher.BeginInvoke(new Action(delegate {
                    int code=proc.ExitCode;
                    running=null;
                    if (source!=null && !source.IsDisposed) UnregisterHotKey(source.Handle,81);
                    Window.WindowState=WindowState.Normal;
                    proc.Dispose();
                    RefreshLaunch();
                    if (code != 0) MessageBox.Show(Window, "Arrêt du jeu (code " + code + "). Consultez logs\\jeu.log ou lancez Jouer.cmd pour voir les messages.", "Blacktsu");
                }));
            };
            proc.Start();
            running=proc;
            proc.StandardInput.Close();
            if (source==null) {
                source=(System.Windows.Interop.HwndSource)PresentationSource.FromVisual(Window);
                source.AddHook(MenuMessage);
            }
            Text("Status").Text=RegisterHotKey(source.Handle,81,0x4003,0x4D)
                ? "Ctrl + Alt + M   /   Menu" : "Menu via Alt + Tab";
            Window.WindowState=WindowState.Minimized;
            RefreshLaunch();
        }

        StackPanel Card(StackPanel page, string title)
        {
            var body = new StackPanel();
            page.Children.Add(new Border { Style=(Style)Window.Resources["Card"], Child=body });
            body.Children.Add(new TextBlock { Text=title, Style=(Style)Window.Resources["Heading"], Margin=new Thickness(0,0,0,10) });
            return body;
        }
        void Hint(StackPanel box,string text)
        {
            box.Children.Add(new TextBlock { Style=(Style)Window.Resources["Hint"], Text=text });
        }
        Button ButtonFor(string title, Action run)
        {
            var button = new Button { Content=title, Margin=new Thickness(3), Padding=new Thickness(12,7,12,7) };
            button.Click += delegate { Guard(run); };
            return button;
        }
        void SliderRow(string title, int initial, int max, Action<int> changed)
        {
            var row = new DockPanel { Margin=new Thickness(0,6,0,6) };
            var value = new TextBlock { Text=initial + " %", Width=58, TextAlignment=TextAlignment.Right };
            DockPanel.SetDock(value,Dock.Right);
            row.Children.Add(value);
            row.Children.Add(new TextBlock { Text=title, Width=181 });
            var slider = new Slider { Minimum=0, Maximum=max, Value=initial, IsSnapToTickEnabled=true, TickFrequency=1 };
            slider.ValueChanged += delegate {
                int n=(int)slider.Value;
                value.Text=n+" %";
                Guard(delegate { changed(n); Save(); });
            };
            row.Children.Add(slider);
            Panel("Sliders").Children.Add(row);
        }
    }
}
