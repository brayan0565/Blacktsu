using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace BlacktsuLauncher
{
    static class PadBinding
    {
        public static readonly string[] Names = {
            "Haut","Bas","Gauche","Droite","Menu","View",null,null,"LB","RB",null,null,
            "A","B","X","Y","RT","LT","Stick gauche ↑","Stick gauche ←","Stick gauche ↓",
            "Stick gauche →","Stick droit ↑","Stick droit ←","Stick droit ↓","Stick droit →"
        };
        public static readonly string[] Defaults = {
            "Up","Down","Left","Right","é","&",null,null,"Tab","Return",null,null,
            "K","L","J","I","Mouse1","Mouse2","Z","Q","S","D","none","none","none","none"
        };
        public static string IniKey(int index) { return "Xbox.Button" + index; }

        public static int Scan(string value, IntPtr layout)
        {
            if (value == "&") return 2;
            if (value == "é") return 3;
            int mouse;
            if (value != null && value.StartsWith("Mouse", StringComparison.Ordinal) &&
                Int32.TryParse(value.Substring(5), out mouse) && mouse >= 1 && mouse <= 5)
                return mouse << 16;
            Key key;
            if (!Enum.TryParse(value, out key) || !Enum.IsDefined(typeof(Key), key) || key == Key.None) return 0;
            uint scan = Win.MapVirtualKeyExW((uint)KeyInterop.VirtualKeyFromKey(key), 4, layout);
            if (scan == 0) return 0;
            bool extended = (scan & 0xFF00) == 0xE000 ||
                key == Key.Left || key == Key.Right || key == Key.Up || key == Key.Down ||
                key == Key.Home || key == Key.End || key == Key.Insert || key == Key.Delete ||
                key == Key.PageUp || key == Key.PageDown || key == Key.RightCtrl || key == Key.RightAlt ||
                key == Key.Divide || key == Key.NumLock || key == Key.LWin || key == Key.RWin || key == Key.Apps;
            return (int)(scan & 255) | (extended ? 256 : 0);
        }

        public static string Label(string value)
        {
            switch (value)
            {
                case "none": return "Non assigné";
                case "Mouse1": return "Clic gauche";
                case "Mouse2": return "Clic droit";
                case "Mouse3": return "Clic molette";
                case "Mouse4": return "Souris 4";
                case "Mouse5": return "Souris 5";
                case "Return": case "Enter": return "Entrée";
                case "Up": return "↑";
                case "Down": return "↓";
                case "Left": return "←";
                case "Right": return "→";
                default: return value != null && value.Length == 2 && value[0] == 'D' && Char.IsDigit(value[1])
                    ? value.Substring(1) : value;
            }
        }
    }

    sealed partial class Launcher
    {
        string[] padValues;
        readonly Button[] padButtons = new Button[PadBinding.Names.Length];
        readonly TextBlock[] padLabels = new TextBlock[PadBinding.Names.Length];
        TextBlock padNotice;
        int capturing = -1;
        int lastSlot = -2;

        void BuildPad()
        {
            var on = Find<CheckBox>("Enabled");
            var other = Find<CheckBox>("OtherApps");
            on.IsChecked = options.Enabled;
            other.IsChecked = options.OtherApps;
            on.Click += delegate { Guard(() => { options.Enabled = on.IsChecked == true; Save(); }); };
            other.Click += delegate { Guard(() => { options.OtherApps = other.IsChecked == true; Save(); }); };
            Btn("Az").Click += delegate { Guard(() => SetStick(false)); };
            Btn("Us").Click += delegate { Guard(() => SetStick(true)); };
            Btn("AlignKeys").Click += delegate { Guard(() => MoveKeys(options.Wasd)); };
            SliderRow("Zone morte des sticks", options.DeadZone, 95, n => options.DeadZone = n);
            SliderRow("Seuil des gâchettes", options.Threshold, 100, n => options.Threshold = n);
            Window.PreviewKeyDown += CapturePadKey;
            Window.PreviewMouseDown += CapturePadMouse;
            Window.Deactivated += delegate { CancelPadCapture(); };

            var diagrams = Panel("Diagram");
            Hint(diagrams, "Cliquez sur une case pour changer sa touche. \u00c9chap annule. Suppr retire l'affectation.");
            padNotice = new TextBlock { Foreground = ColorOf("#FFB779"), TextWrapping = TextWrapping.Wrap };
            diagrams.Children.Add(padNotice);

            BuildBindingDiagrams(diagrams, Place, SetStick);

            diagrams.Children.Add(ButtonFor("R\u00e9initialiser", ResetPad));
            for (int stick = 0; stick < 2; stick++)
            {
                var section = Card(diagrams, stick == 0 ? "Stick gauche" : "Stick droit");
                var row = new UniformGrid { Columns = 2 };
                section.Children.Add(row);
                for (int direction = 0; direction < 4; direction++)
                {
                    int index = 18 + stick * 4 + direction;
                    var value = new TextBlock { TextAlignment = TextAlignment.Center };
                    var button = new Button { Content = value, Margin = new Thickness(4) };
                    row.Children.Add(button);
                    RegisterPadButton(index, button, value);
                }
            }
            RefreshMode();
        }

        static void BuildBindingDiagrams(StackPanel diagrams, Action<Canvas, int, int, int> place, Action<bool> preset)
        {
            var face = Diagram(diagrams, "PadFront.png");
            place(face, 5, 566, 95);
            place(face, 4, 804, 46);
            place(face, 14, 1059, 54);
            place(face, 15, 1401, 225);
            place(face, 13, 1463, 440);
            place(face, 12, 1317, 658);
            place(face, 0, 301, 468);
            place(face, 2, 324, 706);
            place(face, 1, 786, 772);
            place(face, 3, 1013, 753);
            DiagramButton(face, "ZQSD", 111, 87, 324, 134, () => preset(false));
            DiagramButton(face, "WASD", 111, 294, 324, 134, () => preset(true));

            var back = Diagram(diagrams, "PadBack.png");
            place(back, 17, 428, 120);
            place(back, 9, 721, 20);
            place(back, 8, 998, 20);
            place(back, 16, 1323, 120);

        }

        static Canvas Diagram(StackPanel parent, string resource)
        {
            var bitmap = new BitmapImage();
            using (var stream = Resource(resource))
            {
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.StreamSource = stream;
                bitmap.EndInit();
            }
            bitmap.Freeze();
            var canvas = new Canvas { Width = bitmap.PixelWidth, Height = bitmap.PixelHeight };
            canvas.Children.Add(new Image { Source = bitmap, Width = canvas.Width,
                Height = canvas.Height, Stretch = Stretch.Fill, IsHitTestVisible = false });
            parent.Children.Add(new Viewbox { Child = canvas, Stretch = Stretch.Uniform,
                Margin = new Thickness(0, 0, 0, 8) });
            return canvas;
        }

        static Button DiagramButton(Canvas canvas, string name, int x, int y, int width, int height, Action click)
        {
            var border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
            border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
            var content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            content.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(content);
            var button = new Button { Style = null, Width = width, Height = height,
                Background = Brushes.Transparent, BorderThickness = new Thickness(5),
                BorderBrush = Brushes.Transparent, Cursor = Cursors.Hand, ToolTip = name,
                Template = new ControlTemplate(typeof(Button)) { VisualTree = border } };
            System.Windows.Automation.AutomationProperties.SetName(button, name);
            button.Click += delegate { click(); };
            Canvas.SetLeft(button, x);
            Canvas.SetTop(button, y);
            canvas.Children.Add(button);
            return button;
        }

        static TextBlock DiagramValue()
        {
            return new TextBlock { Foreground = Brushes.Black, FontWeight = FontWeights.Bold,
                Width = 190, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center };
        }

        void Place(Canvas canvas, int index, int x, int y)
        {
            var value = DiagramValue();
            var button = DiagramButton(canvas, PadBinding.Names[index], x, y, 203, 200,
                () => StartPadCapture(index));
            button.Content = value;
            padButtons[index] = button;
            padLabels[index] = value;
        }

        void RegisterPadButton(int index, Button button, TextBlock value)
        {
            button.Click += delegate { StartPadCapture(index); };
            padButtons[index] = button;
            padLabels[index] = value;
        }

        void StartPadCapture(int index)
        {
            capturing = index;
            padNotice.Text = "";
            PaintPad();
        }
        void RefreshMode()
        {
            var values = (string[])PadBinding.Defaults.Clone();
            if (options.Wasd) { values[18] = "W"; values[19] = "A"; }
            for (int i = 0; i < values.Length; i++)
                if (values[i] != null) values[i] = bindings.Get(PadBinding.IniKey(i), values[i]);
            if (padValues == null || !padValues.SequenceEqual(values))
            {
                padValues = values;
                if (xbox != null) xbox.Set(options, values);
            }
            Btn("Az").Background = options.Wasd ? Dark : Red;
            Btn("Us").Background = options.Wasd ? Red : Dark;
            string target = options.Wasd ? "WASD" : "ZQSD";
            Text("MatchHint").Text = "Déplacements du jeu • " + Movement();
            Btn("AlignKeys").Visibility = Movement() == target ? Visibility.Collapsed : Visibility.Visible;
            PaintPad();
        }
        void PaintPad()
        {
            for (int i = 0; i < padButtons.Length; i++)
            {
                if (padButtons[i] == null) continue;
                bool active = xbox != null && (xbox.Active & (1 << i)) != 0;
                bool editing = capturing == i;
                string label = editing ? "Appuyez sur une touche\u2026" : PadBinding.Label(padValues[i]);
                if (i < 18)
                {
                    bool original = !editing && padValues[i] == PadBinding.Defaults[i];
                    padLabels[i].Text = original ? "" : label;
                    padLabels[i].FontSize = label.Length == 1 ? 145 : label.Length <= 4 ? 65 : 35;
                    padButtons[i].Background = original ? Brushes.Transparent : Brushes.White;
                    padButtons[i].BorderBrush = editing || active ? Red : Brushes.Transparent;
                }
                else
                {
                    padLabels[i].Text = editing ? label : PadBinding.Names[i] + "  ·  " + label;
                    padButtons[i].Background = editing || active ? Red : Dark;
                }
            }
        }
        void CancelPadCapture()
        {
            if (capturing < 0) return;
            capturing = -1;
            PaintPad();
        }
        void CapturePadKey(object sender, KeyEventArgs e)
        {
            if (capturing < 0) return;
            e.Handled = true;
            if (e.IsRepeat) return;
            Key key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (key == Key.Escape) { CancelPadCapture(); return; }
            if (key == Key.Delete) { CommitPad("none"); return; }
            string value = key.ToString();
            if (PadBinding.Scan(value, Win.GetKeyboardLayout(0)) != 0) CommitPad(value);
            else padNotice.Text = "Touche non reconnue. Essayez une autre touche.";
        }
        void CapturePadMouse(object sender, MouseButtonEventArgs e)
        {
            if (capturing < 0) return;
            e.Handled = true;
            int button = e.ChangedButton == MouseButton.Left ? 1 :
                         e.ChangedButton == MouseButton.Right ? 2 :
                         e.ChangedButton == MouseButton.Middle ? 3 :
                         e.ChangedButton == MouseButton.XButton1 ? 4 : 5;
            CommitPad("Mouse" + button);
        }
        void CommitPad(string value)
        {
            int index = capturing;
            CancelPadCapture();
            Guard(delegate {
                int scan = PadBinding.Scan(value, Win.GetKeyboardLayout(0));
                var duplicates = PadBinding.Names.Where((name,i) => i != index && name != null &&
                    scan != 0 && PadBinding.Scan(padValues[i], Win.GetKeyboardLayout(0)) == scan);
                string names = String.Join(", ", duplicates);
                bindings.Set(PadBinding.IniKey(index), value);
                RefreshMode();
                padNotice.Text = names.Length == 0 ? "" : "Touche déjà utilisée par " + names + ". Affectation enregistrée.";
                Text("Status").Text = "Affectation enregistrée";
            });
        }
        void SetStick(bool wasd)
        {
            int[] indices = {18,19,20,21};
            bindings.SetMany(indices.Select(PadBinding.IniKey).ToArray(),
                wasd ? new[]{"W","A","S","D"} : new[]{"Z","Q","S","D"});
            options.Wasd = wasd;
            RefreshMode();
            Save();
            padNotice.Text = "";
        }
        void ResetPad()
        {
            var indices = Enumerable.Range(0, PadBinding.Defaults.Length).Where(i => PadBinding.Defaults[i] != null).ToArray();
            bindings.SetMany(indices.Select(PadBinding.IniKey).ToArray(),
                indices.Select(i => options.Wasd && i == 18 ? "W" : options.Wasd && i == 19 ? "A" : PadBinding.Defaults[i]).ToArray());
            RefreshMode();
            padNotice.Text = "Affectations par défaut rétablies.";
        }
        void UpdatePad()
        {
            int slot = xbox.Slot;
            if (slot != lastSlot)
            {
                lastSlot = slot;
                Text("Controller").Text = slot < 0 ? "Manette déconnectée" : "Manette connectée  " + (slot+1);
                Find<Ellipse>("Led").Fill = slot < 0 ? Muted : Brushes.SpringGreen;
            }
            Text("Error").Text = xbox.Error ?? "";
            PaintPad();
        }
    }
}
