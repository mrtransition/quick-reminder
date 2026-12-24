using System;
using System.IO;
using System.Text;

namespace QuickReminder.Core
{
    public static class Log
    {
        static readonly object Gate = new object();
        static bool enabled;
        static string filePath = "";

        public static bool Enabled
        {
            get { return enabled; }
        }

        public static void Init(bool on, string path)
        {
            lock (Gate)
            {
                enabled = on;
                filePath = path ?? "";
            }
        }

        public static void Info(string evt, string data)
        {
            Write("INFO", evt, data, null);
        }

        public static void Warn(string evt, string data)
        {
            Write("WARN", evt, data, null);
        }

        public static void Error(string evt, string data, Exception ex)
        {
            Write("ERROR", evt, data, ex);
        }

        static void Write(string level, string evt, string data, Exception ex)
        {
            if (!enabled || string.IsNullOrEmpty(filePath)) return;
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"));
                sb.Append(" [").Append(level).Append("]");
                sb.Append(" event=").Append(evt ?? "");
                if (!string.IsNullOrEmpty(data)) sb.Append(" ").Append(data);
                if (ex != null) sb.Append(" error=\"").Append((ex.GetType().Name + ": " + ex.Message).Replace("\"", "'").Replace("\r", " ").Replace("\n", " ")).Append("\"");
                sb.AppendLine();
                lock (Gate)
                {
                    string dir = Path.GetDirectoryName(filePath);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    File.AppendAllText(filePath, sb.ToString(), new UTF8Encoding(false));
                }
            }
            catch { }
        }
    }
}
