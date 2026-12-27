using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace BlacktsuLauncher
{
    sealed partial class Launcher
    {
        readonly Ini bindings=new Ini("bindings.ini","");
        const string videoPath=@"data\7952987A\settings.ini";
        readonly Ini picture=new Ini(videoPath,"picture"), advanced=new Ini(videoPath,"untested");
        static readonly string[] move={"MoveUp","MoveLeft","MoveDown","MoveRight"};
        static readonly string[] groups={
            "Déplacements|MoveUp:Avancer|MoveLeft:Gauche|MoveDown:Reculer|MoveRight:Droite|Sprint:Sprint|Dive:Plonger",
            "Caméra et actions|LookUp:Regarder en haut|LookDown:Regarder en bas|LookLeft:Regarder à gauche|LookRight:Regarder à droite|Focus:Concentration|SwitchShoulder:Changer d’épaule|QuickThrow:Lancer rapide|RightStickMouse:Stick droit à la souris",
            "Boutons du jeu|A:A|B:B|X:X|Y:Y|RT:RT|LT:LT|LB:LB|RB:RB|LS:Clic gauche (LS)|RS:Clic droit (RS)|Menu:Menu|View:Affichage (View)|DpadUp:Croix ↑|DpadLeft:Croix ←|DpadDown:Croix ↓|DpadRight:Croix →",
            "Véhicules|VehicleAim:Viser|Horn:Klaxon|Handbrake:Frein à main|Headlights:Phares|AircraftYawLeft:Lacet gauche|AircraftYawRight:Lacet droit|AircraftPitchForward:Piquer|AircraftPitchBack:Cabrer|AircraftGear:Train d’atterrissage"
        };
        string Movement()
        {
            return String.Concat(move.Select(k=>bindings.Get(k,"?").Split(',')[0].Trim()));
        }
        void MoveKeys(bool wasd)
        {
            string target=wasd?"WASD":"ZQSD";
            if (MessageBox.Show(Window,"Remplacer les quatre affectations de déplacement par " + target +
                " ? Les autres actions restent inchangées. Vérifiez les éventuels doublons, notamment Q pour RB.",
                "Déplacements",MessageBoxButton.OKCancel,MessageBoxImage.Question)!=MessageBoxResult.OK) return;
            bindings.SetMany(move,target.Select(c=>c.ToString()).ToArray());
            BuildKeys();
            RefreshMode();
            Text("Status").Text="Déplacements enregistrés";
        }

        static readonly string[] diagramKeys = {
            "DpadUp","DpadDown","DpadLeft","DpadRight","Menu","View",null,null,"LB","RB",null,null,
            "A","B","X","Y","RT","LT"
        };
        readonly Dictionary<int, Action> refreshDiagramKeys = new Dictionary<int, Action>();

        void PlaceKey(Canvas canvas, int index, int x, int y)
        {
            string key = diagramKeys[index];
            string title = PadBinding.Names[index];
            var value = DiagramValue();
            Button button = DiagramButton(canvas, title, x, y, 203, 200, () => Guard(() => {
                string before = bindings.Get(key, "none");
                string result = Capture(title, true);
                if (result == null) return;
                if (bindings.Get(key, "none") != before)
                    throw new InvalidOperationException("Cette commande a changé dans le fichier. Réessayez.");
                var alternatives = before.Split(',').Skip(1).Select(part => part.Trim())
                    .Where(part => part.Length > 0 && !part.Equals("none", StringComparison.OrdinalIgnoreCase)
                        && !part.Equals(result, StringComparison.OrdinalIgnoreCase)).ToList();
                if (result.Length > 0) alternatives.Insert(0, result);
                bindings.Set(key, alternatives.Count == 0 ? "none" : String.Join(", ", alternatives));
                BuildKeys();
                RefreshMode();
                Text("Status").Text = "Touche enregistrée";
            }));
            button.Content = value;
            refreshDiagramKeys[index] = delegate {
                string primary = bindings.Get(key, "none").Split(',')[0].Trim();
                bool original = primary.Equals(PadBinding.Defaults[index], StringComparison.OrdinalIgnoreCase)
                    || (primary == "Enter" && index == 9);
                string label = PadBinding.Label(primary.Length == 0 ? "none" : primary);
                value.Text = original ? "" : label;
                value.FontSize = label.Length == 1 ? 145 : label.Length <= 4 ? 65 : 35;
                button.Background = original ? Brushes.Transparent : Brushes.White;
            };
            refreshDiagramKeys[index]();
        }

        void BuildKeys()
        {
            StackPanel page=Panel("Keys");
            page.Children.Clear();
            refreshDiagramKeys.Clear();
            Hint(page,"Cliquez sur une case pour modifier la touche principale du jeu.");
            BuildBindingDiagrams(page, PlaceKey, MoveKeys);
            var preset=Card(page,"Disposition du clavier");
            Hint(preset,"Cliquez sur une touche pour la remplacer ou sur + pour en ajouter une. Les changements sont enregistrés dans bindings.ini.");
            var buttons=new WrapPanel();
            buttons.Children.Add(ButtonFor("ZQSD",()=>MoveKeys(false)));
            buttons.Children.Add(ButtonFor("WASD",()=>MoveKeys(true)));
            buttons.Children.Add(ButtonFor("Relire le fichier",BuildKeys));
            preset.Children.Add(buttons);
            foreach (string group in groups)
            {
                string[] entries=group.Split('|');
                StackPanel box=Card(page,entries[0]);
                foreach (string item in entries.Skip(1))
                {
                    string[] parts=item.Split(':');
                    string key=parts[0], title=parts[1];
                    var row=new DockPanel { Margin=new Thickness(0,2,0,2) };
                    var keys=new WrapPanel { MaxWidth=320, HorizontalAlignment=HorizontalAlignment.Right };
                    DockPanel.SetDock(keys,Dock.Right);
                    row.Children.Add(keys);
                    row.Children.Add(new TextBlock { Text=title, ToolTip=key });
                    box.Children.Add(row);
                    RenderKeys(keys,key,title);
                }
            }
        }
        void RenderKeys(WrapPanel keys,string key,string title)
        {
            keys.Children.Clear();
            string current=bindings.Get(key,"none");
            var list=current.Split(',').Select(x=>x.Trim()).Where(x=>x!="" && x.ToLowerInvariant()!="none").ToList();
            for (int i=0;i<=list.Count;i++)
            {
                int index=i;
                bool add=i==list.Count;
                var b=ButtonFor(add?(list.Count==0?"Non assigné  +":"＋"):list[i],delegate {
                    string result=Capture(title,!add);
                    if (result==null) return;
                    if (bindings.Get(key,"none")!=current)
                    {
                        RenderKeys(keys,key,title);
                        throw new InvalidOperationException("Cette commande a changé dans le fichier. Réessayez.");
                    }
                    var edited=new List<string>(list);
                    if (!add) edited.RemoveAt(index);
                    if (result!="" && !edited.Contains(result,StringComparer.OrdinalIgnoreCase)) edited.Insert(index,result);
                    bindings.Set(key,edited.Count==0?"none":String.Join(", ",edited));
                    RenderKeys(keys,key,title);
                    int diagramIndex = Array.IndexOf(diagramKeys, key);
                    if (diagramIndex >= 0) refreshDiagramKeys[diagramIndex]();
                    RefreshMode();
                    Text("Status").Text="Touche enregistrée";
                });
                b.MinWidth=add?38:80;
                b.ToolTip=add?"Ajouter une touche":"Remplacer ou retirer";
                keys.Children.Add(b);
            }
        }

        static string ToBinding(Key k)
        {
            if (k>=Key.A && k<=Key.Z) return k.ToString();
            if (k>=Key.D0 && k<=Key.D9) return ((int)k-(int)Key.D0).ToString();
            if (k>=Key.F1 && k<=Key.F12) return k.ToString();
            switch (k)
            {
                case Key.LeftShift: case Key.RightShift: return "Shift";
                case Key.LeftCtrl: case Key.RightCtrl: return "Ctrl";
                case Key.LeftAlt: case Key.RightAlt: return "Alt";
                case Key.Escape: return "Esc";
                case Key.Return: return "Enter";
                case Key.Back: return "Backspace";
                case Key.CapsLock: return "CapsLock";
                case Key.Space: case Key.Up: case Key.Down: case Key.Left: case Key.Right:
                case Key.Tab: case Key.Home: case Key.End: case Key.Insert: case Key.Delete: return k.ToString();
                default: return null;
            }
        }
        string Capture(string title, bool canClear)
        {
            var root=new StackPanel { Margin=new Thickness(22) };
            var dialog=new Window { Owner=Window, WindowStartupLocation=WindowStartupLocation.CenterOwner,
                Title=title, Width=470, SizeToContent=SizeToContent.Height, ResizeMode=ResizeMode.NoResize,
                Background=Window.Background, Foreground=Brushes.White, FontSize=15, Content=root };
            root.Resources.MergedDictionaries.Add(Window.Resources);
            var prompt=new TextBlock { Text="Appuyez sur la touche à affecter à « "+title+" »." };
            root.Children.Add(prompt);
            string result=null;
            Action<string> done=x=>{ result=x; dialog.Close(); };
            var mouse=new WrapPanel { Margin=new Thickness(0,16,0,8) };
            string[] names={"Clic gauche","Clic droit","Molette","Souris 4","Souris 5"};
            for (int i=0;i<names.Length;i++)
            {
                string code="Mouse"+(i+1);
                mouse.Children.Add(ButtonFor(names[i],()=>done(code)));
            }
            root.Children.Add(mouse);
            var controls=new WrapPanel();
            if (canClear) controls.Children.Add(ButtonFor("Retirer",()=>done("")));
            controls.Children.Add(ButtonFor("Annuler",()=>done(null)));
            root.Children.Add(controls);
            dialog.PreviewKeyDown+=(s,e)=>{
                Key k=e.Key==Key.System?e.SystemKey:e.Key;
                if (k==Key.F4 && Keyboard.Modifiers==ModifierKeys.Alt) return;
                e.Handled=true;
                if (e.IsRepeat) return;
                string input=ToBinding(k);
                if (input==null) prompt.Text="Touche non reconnue. Essayez une autre touche.";
                else done(input);
            };
            dialog.ShowDialog();
            return result;
        }

        static string Localize(string v)
        {
            switch(v) {
                case "default":return "Par défaut";
                case "low":return "Faible";
                case "medium":return "Moyenne";
                case "high":return "Élevée";
                case "ultra":return "Ultra";
                case "native":return "Natif";
                case "ultra quality":return "Ultra qualité";
                case "quality":return "Qualité";
                case "balanced":return "Équilibré";
                case "performance":return "Performance";
                case "full":return "Pleine résolution";
                case "1 level down":return "−1 niveau";
                case "2 levels down":return "−2 niveaux";
                case "off":return "Désactivé";
                case "on":return "Activé";
                default:return v.Replace("x"," × ");
            }
        }
        void Choice(StackPanel box,string title,string[] values,string initial,Action<string> apply)
        {
            var row=new DockPanel { Margin=new Thickness(0,5,0,5) };
            var combo=new ComboBox { Width=180, Padding=new Thickness(12,6,12,6), FontSize=14 };
            if (!values.Contains(initial)) values=values.Concat(new[]{initial}).ToArray();
            combo.ItemsSource=values.Select(Localize).ToArray();
            combo.SelectedIndex=Array.IndexOf(values,initial);
            combo.SelectionChanged+=delegate { Guard(delegate {
                apply(values[combo.SelectedIndex]);
                Text("Status").Text="Réglages enregistrés";
            }); };
            DockPanel.SetDock(combo,Dock.Right);
            row.Children.Add(combo);
            row.Children.Add(new TextBlock { Text=title });
            box.Children.Add(row);
        }
        void Setting(StackPanel page,Ini ini,string title,string key,string choices)
        {
            Choice(page,title,choices.Split(' '),ini.Get(key,"default"),v=>ini.Set(key,v));
        }
        StackPanel Terminal(StackPanel page,string title)
        {
            var box=new StackPanel();
            page.Children.Add(new Border { Child=box, Padding=new Thickness(18,14,18,14),
                BorderThickness=new Thickness(1), BorderBrush=ColorOf("#245446"), Margin=new Thickness(0,0,0,10) });
            box.Children.Add(new TextBlock { Text=title, FontSize=16, Foreground=ColorOf("#62F7BC"),
                FontWeight=FontWeights.Bold, Margin=new Thickness(0,0,0,8) });
            return box;
        }
        void Preset(int tier)
        {
            string q=new[]{"default","low","medium","high"}[tier];
            picture.SetMany(new[]{"upscaler_mode","texture_detail","upscaler_sharpening","draw_scale","motion_blur"},
                new[]{new[]{"default","0.4","performance","quality"}[tier],
                    new[]{"default","1 level down","full","full"}[tier],
                    tier==0?"default":"0.3",new[]{"default","70%","90%","100%"}[tier],tier==0?"default":"off"});
            string[] keys={"directional_shadow_quality","volumetrics_quality","water_quality","reflection_quality","particle_quality","local_shadow_quality"};
            advanced.SetMany(keys,keys.Select(k=>q).ToArray());
            BuildVideo();
            Text("Status").Text="Profil enregistré";
        }
        void BuildVideo()
        {
            var page=Panel("Video");
            page.Children.Clear();
            var screen=Terminal(page,"> GTX 1060   /   6 Go     [ 01 • RENDU ]");
            var profiles=new WrapPanel();
            string[] labels={"Stable","Léger","Équilibré","Qualité"};
            for(int i=0;i<labels.Length;i++) {
                int tier=i;
                var button=ButtonFor(labels[i],()=>Preset(tier));
                button.Background=ColorOf("#164635");
                button.ToolTip="Modifie le rendu FSR, les textures, la distance, le flou, les ombres, les volumes, les particules, l’eau et les reflets.";
                profiles.Children.Add(button);
            }
            screen.Children.Add(profiles);
            Hint(screen,"Sauvegarde automatique • Relance le jeu pour appliquer les réglages graphiques.");
            Choice(screen,"Résolution",Options.Resolutions,options.Resolution,v=>{ options.Resolution=v; Save(); });
            Choice(screen,"Génération d’images",new[]{"off","MVFG 2×"},options.Mvfg?"MVFG 2×":"off",v=>{ options.Mvfg=v!="off"; Save(); });
            Choice(screen,"FSR • résolution interne",new[]{"default","0.4","0.45","performance","balanced","quality","ultra quality","native"},picture.Get("upscaler_mode","default"),v=>picture.Set("upscaler_mode",v));
            Choice(screen,"Textures • mémoire vidéo",new[]{"default","full","1 level down","2 levels down"},picture.Get("texture_detail","default"),v=>picture.Set("texture_detail",v));
            Setting(screen,picture,"Netteté FSR","upscaler_sharpening","default off 0.1 0.2 0.3 0.4 0.5 0.6 0.7 0.8 0.9 1");
            Hint(screen,"Stable conserve la résolution et le choix MVFG. Par défaut, FSR à 40 %, textures complètes et netteté désactivée.");
            var world=Terminal(page,"> 02   /   MONDE ET DISTANCES");
            const string density="default 0% 10% 25% 40% 50% 65% 75% 85% 100% 125% 150%";
            Setting(world,picture,"Distance d’affichage","draw_scale","default 20% 30% 40% 50% 60% 70% 80% 90% 100% 125% 150%");
            Setting(world,picture,"Densité des piétons","crowd_density",density);
            Setting(world,picture,"Densité du trafic","traffic_density",density);
            Setting(world,picture,"Flou de mouvement","motion_blur","default off on");
            Setting(world,picture,"Profondeur de champ","depth_of_field","default off on");
            Setting(world,picture,"Distorsion de chaleur","heat_haze","default off on");
            var detail=Terminal(page,"> 03   /   OMBRES ET EFFETS");
            Hint(detail,"Options expérimentales de Blacktsu. Réglez-les avant de lancer le jeu.");
            const string quality="default low medium high ultra";
            Setting(detail,advanced,"Ombres du soleil","directional_shadow_quality",quality);
            Setting(detail,advanced,"Ombres locales","local_shadow_quality",quality);
            Setting(detail,advanced,"Particules","particle_quality",quality);
            Setting(detail,advanced,"Effets volumétriques","volumetrics_quality",quality);
            Setting(detail,advanced,"Eau","water_quality",quality);
            Setting(detail,advanced,"Reflets","reflection_quality",quality);
            const string distance="default 0.25 0.5 0.75 1 1.5 2 4";
            Setting(detail,advanced,"Distance des objets","lod_scale",distance);
            Setting(detail,advanced,"Distance de l’herbe","grass_lod",distance);
            page.Children.Add(ButtonFor("Relire les réglages du jeu",BuildVideo));
        }
    }
}
