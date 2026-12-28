using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace QuickReminder.Core
{
    public static class BackupManager
    {
        public const int DefaultKeep = 10;

        public static List<string> BackupFile(string dataPath, string backupDir, int keep)
        {
            List<string> created = new List<string>();
            if (string.IsNullOrEmpty(dataPath) || !File.Exists(dataPath)) return created;
            if (string.IsNullOrEmpty(backupDir)) backupDir = Path.Combine(Path.GetDirectoryName(dataPath), "backups");
            if (keep < 1) keep = DefaultKeep;
            try
            {
                string text = File.ReadAllText(dataPath, Encoding.UTF8);
                if (text.Trim().Length == 0) return created;
                Directory.CreateDirectory(backupDir);
                string baseName = Path.GetFileNameWithoutExtension(dataPath);
                string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
                string target = Path.Combine(backupDir, baseName + "-" + stamp + ".md");
                string tmp = target + ".tmp";
                File.WriteAllText(tmp, text, new UTF8Encoding(false));
                if (File.Exists(target)) File.Delete(target);
                File.Move(tmp, target);
                created.Add(target);
                Rotate(backupDir, baseName, keep);
            }
            catch { }
            return created;
        }

        public static void Rotate(string backupDir, string baseName, int keep)
        {
            try
            {
                if (!Directory.Exists(backupDir)) return;
                List<string> files = new List<string>(Directory.GetFiles(backupDir, baseName + "-*.md"));
                files.Sort(StringComparer.OrdinalIgnoreCase);
                while (files.Count > keep)
                {
                    try { File.Delete(files[0]); } catch { }
                    files.RemoveAt(0);
                }
            }
            catch { }
        }

        public static List<string> ListBackups(string dataPath, string backupDir)
        {
            List<string> res = new List<string>();
            if (string.IsNullOrEmpty(backupDir)) backupDir = Path.Combine(Path.GetDirectoryName(dataPath), "backups");
            try
            {
                if (Directory.Exists(backupDir))
                {
                    res.AddRange(Directory.GetFiles(backupDir, "*.md"));
                    res.Sort(StringComparer.OrdinalIgnoreCase);
                    res.Reverse();
                }
            }
            catch { }
            return res;
        }
    }
}
