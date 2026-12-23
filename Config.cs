using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace QuickReminder
{
    public class Config
    {
        public string VaultRoot = "";
        public string DataRel = "00-inbox/human/reminders.md";
        public string Hotkey = "Ctrl+Alt+R";
        public bool AutoStart = true;
        public int SnoozeMinutes = 10;

        public static string ExeDir
        {
            get { return Path.GetDirectoryName(Application.ExecutablePath); }
        }

        public static string ConfigPath
        {
            get { return Path.Combine(ExeDir, "config.ini"); }
        }

        public string DataPath
        {
            get
            {
                string data = DataRel;
                if (string.IsNullOrEmpty(data)) data = "00-inbox/human/reminders.md";
                if (Path.IsPathRooted(data)) return data;
                string root = VaultRoot;
                if (string.IsNullOrEmpty(root)) root = ExeDir;
                return Path.GetFullPath(Path.Combine(root, data.Replace('/', Path.DirectorySeparatorChar)));
            }
        }

        static string DetectVault()
        {
            try
            {
                DirectoryInfo dir = new DirectoryInfo(ExeDir);
                for (int i = 0; i < 6 && dir != null; i++)
                {
                    if (Directory.Exists(Path.Combine(dir.FullName, "00-inbox")) &&
                        File.Exists(Path.Combine(dir.FullName, "AGENTS.md")))
                        return dir.FullName;
                    dir = dir.Parent;
                }
            }
            catch { }
            return "";
        }

        public static Config Load()
        {
            Config c = new Config();
            c.VaultRoot = DetectVault();
            bool exists = File.Exists(ConfigPath);
            if (exists)
            {
                try
                {
                    foreach (string raw in File.ReadAllLines(ConfigPath, Encoding.UTF8))
                    {
                        string line = raw.Trim();
                        if (line.Length == 0 || line.StartsWith("#")) continue;
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        string k = line.Substring(0, eq).Trim().ToLowerInvariant();
                        string v = line.Substring(eq + 1).Trim();
                        if (k == "vault") { if (v.Length > 0) c.VaultRoot = v; }
                        else if (k == "data") { if (v.Length > 0) c.DataRel = v; }
                        else if (k == "hotkey") { if (v.Length > 0) c.Hotkey = v; }
                        else if (k == "autostart") c.AutoStart = (v == "true" || v == "1" || v == "yes");
                        else if (k == "snooze")
                        {
                            int n;
                            if (int.TryParse(v, out n) && n > 0 && n <= 1440) c.SnoozeMinutes = n;
                        }
                    }
                }
                catch { }
            }
            if (!exists) c.Save();
            return c;
        }

        public void Save()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# QuickReminder 配置");
                sb.AppendLine("# vault 留空表示自动从程序所在位置向上查找包含 00-inbox 与 AGENTS.md 的库根目录");
                sb.AppendLine("vault=" + VaultRoot);
                sb.AppendLine("data=" + DataRel);
                sb.AppendLine("hotkey=" + Hotkey);
                sb.AppendLine("autostart=" + (AutoStart ? "true" : "false"));
                sb.AppendLine("snooze=" + SnoozeMinutes);
                string tmp = ConfigPath + ".tmp";
                File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
                if (File.Exists(ConfigPath)) File.Replace(tmp, ConfigPath, null);
                else File.Move(tmp, ConfigPath);
            }
            catch { }
        }
    }

    public static class AutoStart
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string ValueName = "QuickReminder";

        public static void Set(bool on)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (k == null) return;
                    if (on) k.SetValue(ValueName, "\"" + Application.ExecutablePath + "\"");
                    else k.DeleteValue(ValueName, false);
                }
            }
            catch { }
        }
    }
}
