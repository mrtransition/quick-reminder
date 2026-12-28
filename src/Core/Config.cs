using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace QuickReminder.Core
{
    public class Config
    {
        public string BaseDir = "";
        public string DataRel = "reminders.md";
        public string Hotkey = "Ctrl+Alt+R";
        public bool AutoStart = true;
        public int SnoozeMinutes = 10;
        public bool LogEnabled = false;
        public string WebhookUrl = "";
        public string WebhookFormat = "json";
        public bool WebhookHideBody = false;
        public string Theme = "light";

        public static string ExeDir
        {
            get
            {
                string loc = "";
                try { loc = typeof(Config).Assembly.Location; } catch { }
                if (string.IsNullOrEmpty(loc)) loc = AppDomain.CurrentDomain.BaseDirectory;
                return Path.GetDirectoryName(loc);
            }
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
                if (string.IsNullOrEmpty(data)) data = "reminders.md";
                if (Path.IsPathRooted(data)) return data;
                string root = BaseDir;
                if (string.IsNullOrEmpty(root)) root = ExeDir;
                return Path.GetFullPath(Path.Combine(root, data.Replace('/', Path.DirectorySeparatorChar)));
            }
        }

        public static Config Load()
        {
            Config c = new Config();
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
                        if (k == "base" || k == "vault") { if (v.Length > 0) c.BaseDir = v; }
                        else if (k == "data") { if (v.Length > 0) c.DataRel = v; }
                        else if (k == "hotkey") { if (v.Length > 0) c.Hotkey = v; }
                        else if (k == "autostart") c.AutoStart = (v == "true" || v == "1" || v == "yes");
                        else if (k == "snooze")
                        {
                            int n;
                            if (int.TryParse(v, out n) && n > 0 && n <= 1440) c.SnoozeMinutes = n;
                        }
                        else if (k == "log") c.LogEnabled = IsTrue(v);
                        else if (k == "webhook") c.WebhookUrl = v;
                        else if (k == "webhook_hide" || k == "webhook_hide_body") c.WebhookHideBody = IsTrue(v);
                        else if (k == "webhook_format")
                        {
                            string f = v.ToLowerInvariant();
                            if (f == "json" || f == "text" || f == "wecom" || f == "bark" || f == "telegram") c.WebhookFormat = f;
                        }
                        else if (k == "theme")
                        {
                            string th = v.ToLowerInvariant();
                            if (th == "light" || th == "dark") c.Theme = th;
                        }
                    }
                }
                catch { }
            }
            if (!exists) c.Save();
            return c;
        }

        static bool IsTrue(string v)
        {
            v = (v ?? "").Trim().ToLowerInvariant();
            return v == "true" || v == "1" || v == "yes" || v == "on";
        }

        public void Save()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# QuickReminder 配置");
                sb.AppendLine("# base 数据根目录；留空表示程序所在目录");
                sb.AppendLine("base=" + BaseDir);
                sb.AppendLine("data=" + DataRel);
                sb.AppendLine("hotkey=" + Hotkey);
                sb.AppendLine("autostart=" + (AutoStart ? "true" : "false"));
                sb.AppendLine("snooze=" + SnoozeMinutes);
                sb.AppendLine("# log 开启结构化日志，默认关闭；日志写入程序目录 QuickReminder.log");
                sb.AppendLine("log=" + (LogEnabled ? "true" : "false"));
                sb.AppendLine("# webhook 到点 POST 通知地址，留空关闭；格式 json/text/wecom/bark/telegram");
                sb.AppendLine("webhook=" + WebhookUrl);
                sb.AppendLine("webhook_format=" + WebhookFormat);
                sb.AppendLine("# webhook_hide=true 时仅发送“有一条提醒待查看”");
                sb.AppendLine("webhook_hide=" + (WebhookHideBody ? "true" : "false"));
                sb.AppendLine("# theme 界面主题：light / dark");
                sb.AppendLine("theme=" + Theme);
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
                    if (on) k.SetValue(ValueName, "\"" + typeof(AutoStart).Assembly.Location + "\"");
                    else k.DeleteValue(ValueName, false);
                }
            }
            catch { }
        }
    }
}
