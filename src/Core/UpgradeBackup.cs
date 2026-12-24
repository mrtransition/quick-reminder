using System;
using System.IO;
using System.Text;

namespace QuickReminder.Core
{
    public static class UpgradeBackup
    {
        public static string MarkerPath
        {
            get { return Path.Combine(Config.ExeDir, ".quickreminder.version"); }
        }

        public static string CheckAndBackup(string dataPath, string currentVersion)
        {
            string backupPath = null;
            try
            {
                string oldVersion = "";
                if (File.Exists(MarkerPath))
                {
                    try { oldVersion = File.ReadAllText(MarkerPath, Encoding.UTF8).Trim(); }
                    catch { }
                }
                if (!string.IsNullOrEmpty(oldVersion) && oldVersion != currentVersion && File.Exists(dataPath))
                {
                    string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
                    backupPath = dataPath + ".backup-" + oldVersion + "-" + stamp;
                    int n = 1;
                    while (File.Exists(backupPath))
                    {
                        backupPath = dataPath + ".backup-" + oldVersion + "-" + stamp + "-" + n;
                        n++;
                    }
                    File.Copy(dataPath, backupPath, false);
                    Log.Info("upgrade_backup", "from=" + oldVersion + " to=" + currentVersion + " file=" + Path.GetFileName(backupPath));
                }
            }
            catch (Exception ex)
            {
                Log.Warn("upgrade_backup_failed", "error=\"" + ex.Message.Replace("\"", "'") + "\"");
                backupPath = null;
            }
            try { File.WriteAllText(MarkerPath, currentVersion ?? "", new UTF8Encoding(false)); }
            catch { }
            return backupPath;
        }
    }
}
