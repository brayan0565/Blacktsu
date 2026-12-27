using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace BlacktsuLauncher
{
    public sealed class Options
    {
        public bool Enabled { get; set; }
        public bool Wasd { get; set; }
        public bool OtherApps { get; set; }
        public int DeadZone { get; set; }
        public int Threshold { get; set; }
        public string Resolution { get; set; }
        public bool Mvfg { get; set; }

        public Options()
        {
            DeadZone = 20;
            Threshold = 30;
            Resolution = Resolutions[0];
            Mvfg = true;
        }

        public static readonly string[] Resolutions = { "1280x720", "600x800", "800x600", "1600x900", "1920x1080", "2560x1440" };
        public static Options Load()
        {
            Options o = Files.Read<Options>("lanceur.json") ?? new Options();
            if (Array.IndexOf(Resolutions, o.Resolution) < 0) o.Resolution = Resolutions[0];
            if (o.DeadZone < 0 || o.DeadZone > 95) o.DeadZone = 20;
            if (o.Threshold < 0 || o.Threshold > 100) o.Threshold = 30;
            return o;
        }
        public void Save() { Files.WriteJson("lanceur.json", this); }
    }

    public sealed class Game
    {
        public string exe { get; set; }
        public const string Filename = "game_scarlett_master.exe";
        public static string Load()
        {
            Game game = Files.Read<Game>("game-path.txt");
            return game == null ? "" : game.exe ?? "";
        }
        public static bool Valid(string path)
        {
            return File.Exists(path) && String.Equals(Path.GetFileName(path), Filename, StringComparison.OrdinalIgnoreCase);
        }
        public static void Save(string path)
        {
            if (String.IsNullOrWhiteSpace(path))
            {
                Files.WriteJson("game-path.txt", new { exe = "", folder = "", exeBytes = 0 });
                return;
            }
            if (!Valid(path)) throw new IOException("Sélectionnez le fichier " + Filename + " du jeu.");
            FileInfo file = new FileInfo(path);
            Files.WriteJson("game-path.txt", new {
                imported = DateTimeOffset.Now.ToString("o"), folder = file.DirectoryName,
                exe = file.FullName, exeBytes = file.Length
            });
        }
    }

    static class Files
    {
        public static T Read<T>(string file) where T : class
        {
            if (!File.Exists(file)) return null;
            try { return new JavaScriptSerializer().Deserialize<T>(File.ReadAllText(file)); }
            catch (ArgumentException) { return null; }
            catch (InvalidOperationException) { return null; }
        }
        public static void WriteJson(string file, object data)
        {
            Write(file, new JavaScriptSerializer().Serialize(data), true);
        }
        public static void Write(string file, string content, bool bom)
        {
            string target = Path.GetFullPath(file);
            string temp = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temp, content, new UTF8Encoding(bom, true));
                if (File.Exists(target)) File.Replace(temp, target, null);
                else File.Move(temp, target);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
    }

    // Reload on every edit so changes from F10 and unrelated lines survive.
    sealed class Ini
    {
        readonly string file;
        readonly string heading;
        public Ini(string path, string section) { file = path; heading = section; }

        static Regex Line(string key)
        {
            return new Regex(@"^([ \t]*" + Regex.Escape(key) + @"[ \t]*=[ \t]*)([^#;\r\n]*?)([ \t]*(?:[#;][^\r\n]*)?)(?=\r?$)",
                             RegexOptions.Multiline | RegexOptions.IgnoreCase);
        }
        public string Get(string key, string fallback)
        {
            if (!File.Exists(file)) return fallback;
            MatchCollection m = Line(key).Matches(File.ReadAllText(file));
            return m.Count == 0 ? fallback : m[m.Count - 1].Groups[2].Value;
        }
        public void Set(string key, string value) { SetMany(new[]{key}, new[]{value}); }
        public void SetMany(string[] keys, string[] values)
        {
            string text = "";
            bool bom = false;
            if (File.Exists(file))
            {
                byte[] raw = File.ReadAllBytes(file);
                bom = raw.Length >= 3 && raw[0] == 239 && raw[1] == 187 && raw[2] == 191;
                text = new UTF8Encoding(false, true).GetString(raw, bom ? 3 : 0, raw.Length - (bom ? 3 : 0));
            }
            string nl = text.Contains("\r\n") || text.Length == 0 ? "\r\n" : "\n";
            for (int i=0; i<keys.Length; i++)
                text = ReplaceValue(text,nl,keys[i],values[i]);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file)));
            if (File.Exists(file) && !File.Exists(file + ".avant-lanceur")) File.Copy(file, file + ".avant-lanceur");
            Files.Write(file, text, bom);
        }
        string ReplaceValue(string text,string nl,string key,string value)
        {
            Regex line = Line(key);
            if (line.IsMatch(text))
                text = line.Replace(text, m => m.Groups[1].Value + value + m.Groups[3].Value);
            else
            {
                string insert = key + " = " + value + nl;
                Match section = Regex.Match(text, @"(?im)^\[" + Regex.Escape(heading) + @"\][ \t]*\r?\n");
                if (heading != "" && section.Success) text = text.Insert(section.Index + section.Length, insert);
                else text += nl + (heading == "" ? "" : "[" + heading + "]" + nl) + insert;
            }
            return text;
        }
    }
}
