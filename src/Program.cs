using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using QuickReminder.Core;

namespace QuickReminder.UI
{
    static class Program
    {
        public static Icon AppIcon;

        [DllImport("kernel32.dll")]
        static extern bool AttachConsole(int dwProcessId);

        [DllImport("user32.dll")]
        internal static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        internal static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [STAThread]
        static void Main(string[] args)
        {
            if (args.Length > 0 && (args[0] == "--selftest" || args[0] == "--add" || args[0] == "--list" || args[0] == "--help" || args[0] == "-h" || args[0] == "--version" || args[0] == "-v"))
            {
                try { AttachConsole(-1); } catch { }
                try { Console.OutputEncoding = Encoding.UTF8; } catch { }
                int code = RunCli(args);
                Environment.ExitCode = code;
                return;
            }

            bool createdNew;
            using (Mutex mutex = new Mutex(true, "Local\\QuickReminder.SingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    TrySignalExisting();
                    return;
                }
                LoadIcon();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayHost());
            }
        }

        public static void LoadIcon()
        {
            try { AppIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { AppIcon = null; }
            if (AppIcon == null) AppIcon = SystemIcons.Application;
        }

        static void TrySignalExisting()
        {
            try
            {
                using (EventWaitHandle ev = EventWaitHandle.OpenExisting("Local\\QuickReminder.ShowQuickAdd"))
                {
                    ev.Set();
                }
            }
            catch { }
        }

        public static bool ParseHotkey(string s, out uint mods, out uint vk)
        {
            mods = 0;
            vk = 0;
            if (string.IsNullOrEmpty(s)) return false;
            string[] parts = s.Split('+');
            foreach (string raw in parts)
            {
                string p = raw.Trim().ToLowerInvariant();
                if (p == "ctrl" || p == "control") mods |= 0x2;
                else if (p == "alt") mods |= 0x1;
                else if (p == "shift") mods |= 0x4;
                else if (p == "win" || p == "windows") mods |= 0x8;
                else if (p == "space") vk = 0x20;
                else if (p.Length == 1 && p[0] >= 'a' && p[0] <= 'z') vk = (uint)(p[0] - 'a' + 'A');
                else if (p.Length == 1 && p[0] >= '0' && p[0] <= '9') vk = (uint)(p[0] - '0' + 0x30);
                else if (p.Length >= 2 && p[0] == 'f')
                {
                    int n;
                    if (int.TryParse(p.Substring(1), out n) && n >= 1 && n <= 12) vk = (uint)(0x70 + n - 1);
                }
            }
            return vk != 0 && mods != 0;
        }

        static int RunCli(string[] args)
        {
            if (args[0] == "--version" || args[0] == "-v")
            {
                Console.WriteLine("QuickReminder " + BuildInfo.Version);
                return 0;
            }
            Config cfg = Config.Load();
            Log.Init(cfg.LogEnabled, Path.Combine(Config.ExeDir, "QuickReminder.log"));
            string dataPath = cfg.DataPath;

            if (args[0] == "--help" || args[0] == "-h")
            {
                Console.WriteLine("QuickReminder " + BuildInfo.Version + " - 随时记录，随时提醒");
                Console.WriteLine("用法：");
                Console.WriteLine("  QuickReminder.exe                  启动托盘程序（已在运行时唤出快速记录）");
                Console.WriteLine("  QuickReminder.exe --add \"明天 9:00 交报告\"");
                Console.WriteLine("  QuickReminder.exe --list           列出全部记录");
                Console.WriteLine("  QuickReminder.exe --selftest       运行自检");
                Console.WriteLine("数据文件：" + dataPath);
                return 0;
            }

            if (args[0] == "--selftest") return SelfTest();
            if (args[0] == "--list") return CliList(dataPath);
            if (args[0] == "--add")
            {
                if (args.Length < 2)
                {
                    Console.WriteLine("用法：QuickReminder.exe --add \"明天 9:00 交报告\"");
                    return 1;
                }
                string text = string.Join(" ", args, 1, args.Length - 1);
                ParsedInput p = TimeParser.Parse(text, DateTime.Now);
                if (p.Content.Length == 0)
                {
                    Console.WriteLine("内容为空，未记录。");
                    return 1;
                }
                TaskStore store = new TaskStore(dataPath);
                store.Load();
                store.Add(p.Content, p.Due);
                store.Save();
                if (p.Due.HasValue)
                    Console.WriteLine("已记录：" + p.Content + "  [提醒 " + p.Due.Value.ToString("yyyy-MM-dd HH:mm") + "]");
                else
                    Console.WriteLine("已记录：" + p.Content);
                return 0;
            }
            return 1;
        }

        static int CliList(string dataPath)
        {
            TaskStore store = new TaskStore(dataPath);
            store.Load();
            Console.WriteLine("数据文件：" + dataPath);
            if (store.Items.Count == 0)
            {
                Console.WriteLine("（暂无记录）");
                return 0;
            }
            DateTime now = DateTime.Now;
            foreach (TaskItem it in store.Items)
            {
                string mark = it.Status == 2 ? "x" : (it.Status == 1 ? ">" : " ");
                string when = it.Due.HasValue ? it.Due.Value.ToString("yyyy-MM-dd HH:mm") : "          --    ";
                string flag = "";
                if (it.Status == 0 && it.Due.HasValue && it.Due.Value <= now) flag = " (已超时)";
                Console.WriteLine("- [" + mark + "] " + when + "  " + it.Content + flag);
            }
            return 0;
        }

        static int SelfTest()
        {
            int pass = 0, fail = 0;
            DateTime now = new DateTime(2026, 12, 23, 10, 0, 0);
            object[][] cases = new object[][]
            {
                new object[] { "明天 9:00 交报告", "2026-12-24 09:00", "交报告" },
                new object[] { "明天9点交报告", "2026-12-24 09:00", "交报告" },
                new object[] { "明天 买牛奶", "2026-12-24 09:00", "买牛奶" },
                new object[] { "明天8点半 出门", "2026-12-24 08:30", "出门" },
                new object[] { "今天下午3点 开会", "2026-12-23 15:00", "开会" },
                new object[] { "今晚8点 取快递", "2026-12-23 20:00", "取快递" },
                new object[] { "明晚 8点 聚餐", "2026-12-24 20:00", "聚餐" },
                new object[] { "明早 7点 赶车", "2026-12-24 07:00", "赶车" },
                new object[] { "后天 开会", "2026-12-25 09:00", "开会" },
                new object[] { "12-24 09:00 买礼物", "2026-12-24 09:00", "买礼物" },
                new object[] { "12月24日 9点 买礼物", "2026-12-24 09:00", "买礼物" },
                new object[] { "2026-12-25 08:30 体检", "2026-12-25 08:30", "体检" },
                new object[] { "30分钟后 喝水", "2026-12-23 10:30", "喝水" },
                new object[] { "半小时后 喝水", "2026-12-23 10:30", "喝水" },
                new object[] { "2小时后 写周报", "2026-12-23 12:00", "写周报" },
                new object[] { "1天后 复查", "2026-12-24 10:00", "复查" },
                new object[] { "9:00 交报告", "2026-12-24 09:00", "交报告" },
                new object[] { "14:30 代码评审", "2026-12-23 14:30", "代码评审" },
                new object[] { "周五 10:00 复盘", "2026-12-25 10:00", "复盘" },
                new object[] { "周三 11:00 复盘", "2026-12-23 11:00", "复盘" },
                new object[] { "下周一 10:00 例会", "2026-12-28 10:00", "例会" },
                new object[] { "交报告明天9点", "2026-12-24 09:00", "交报告" },
                new object[] { "提醒我 明天9点 交报告", "2026-12-24 09:00", "交报告" },
                new object[] { "晚上12点 睡觉", "2026-12-24 00:00", "睡觉" },
                new object[] { "下午12点 午饭", "2026-12-23 12:00", "午饭" },
                new object[] { "9点 提醒我 吃药", "2026-12-24 09:00", "吃药" },
                new object[] { "9点半 吃药", "2026-12-24 09:30", "吃药" },
                new object[] { "９点半 吃药", "2026-12-24 09:30", "吃药" },
                new object[] { "明天9点半 吃药", "2026-12-24 09:30", "吃药" },
                new object[] { "晚上9点半 吃药", "2026-12-23 21:30", "吃药" },
                new object[] { "九点30分 吃药", "2026-12-24 09:30", "吃药" },
                new object[] { "9点三十 吃药", "2026-12-24 09:30", "吃药" },
                new object[] { "明天九点 交报告", "2026-12-24 09:00", "交报告" },
                new object[] { "明天九点半 开会", "2026-12-24 09:30", "开会" },
                new object[] { "明天九点三十分 开会", "2026-12-24 09:30", "开会" },
                new object[] { "明天九点零五 出门", "2026-12-24 09:05", "出门" },
                new object[] { "明天九点一刻 出门", "2026-12-24 09:15", "出门" },
                new object[] { "明天九点三刻 出门", "2026-12-24 09:45", "出门" },
                new object[] { "明天十一点 睡觉", "2026-12-24 11:00", "睡觉" },
                new object[] { "明天晚上十点半 睡觉", "2026-12-24 22:30", "睡觉" },
                new object[] { "明天下午三点 开会", "2026-12-24 15:00", "开会" },
                new object[] { "明天２３：４５ 夜宵", "2026-12-24 23:45", "夜宵" },
                new object[] { "明天 23：45 夜宵", "2026-12-24 23:45", "夜宵" },
                new object[] { "明天 9：5 测试", "2026-12-24 09:05", "测试" },
                new object[] { "九点 交报告", "2026-12-24 09:00", "交报告" },
                new object[] { "九点半 交报告", "2026-12-24 09:30", "交报告" },
                new object[] { "三十分钟后 喝水", "2026-12-23 10:30", "喝水" },
                new object[] { "两个小时后 写周报", "2026-12-23 12:00", "写周报" },
                new object[] { "买牛奶", null, "买牛奶" },
                new object[] { "今天买了3个苹果", null, "今天买了3个苹果" },
            };
            foreach (object[] c in cases)
            {
                string input = (string)c[0];
                string expDue = (string)c[1];
                string expContent = (string)c[2];
                ParsedInput p = TimeParser.Parse(input, now);
                bool ok = p.Content == expContent;
                if (expDue == null) ok = ok && !p.Due.HasValue;
                else ok = ok && p.Due.HasValue && p.Due.Value.ToString("yyyy-MM-dd HH:mm") == expDue;
                if (ok)
                {
                    pass++;
                }
                else
                {
                    fail++;
                    Console.WriteLine("FAIL 解析 \"" + input + "\" => due=" + (p.Due.HasValue ? p.Due.Value.ToString("yyyy-MM-dd HH:mm") : "null") + " content=\"" + p.Content + "\"  期望 due=" + (expDue ?? "null") + " content=\"" + expContent + "\"");
                }
            }

            // 存储往返测试
            string dir = Path.Combine(Path.GetTempPath(), "qr_selftest_" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, "reminders.md");
                TaskStore s = new TaskStore(file);
                s.Load();
                s.Add("交报告", new DateTime(2026, 12, 24, 9, 0, 0));
                s.Add("买牛奶", null);
                s.Add("喝水", new DateTime(2026, 12, 23, 10, 30, 0));
                s.Save();

                TaskStore s2 = new TaskStore(file);
                s2.Load();
                bool storeOk = s2.Items.Count == 3;
                if (storeOk)
                {
                    bool found1 = false, found2 = false, found3 = false;
                    foreach (TaskItem it in s2.Items)
                    {
                        if (it.Content == "交报告" && it.Due.HasValue && it.Due.Value == new DateTime(2026, 12, 24, 9, 0, 0) && it.Status == 0) found1 = true;
                        if (it.Content == "买牛奶" && !it.Due.HasValue && it.Status == 0) found2 = true;
                        if (it.Content == "喝水" && it.Due.HasValue && it.Due.Value == new DateTime(2026, 12, 23, 10, 30, 0)) found3 = true;
                    }
                    storeOk = found1 && found2 && found3;
                }
                if (storeOk)
                {
                    foreach (TaskItem it in s2.Items) if (it.Content == "喝水") it.Status = 1;
                    foreach (TaskItem it in s2.Items) if (it.Content == "交报告") it.Status = 2;
                    s2.Save();
                    TaskStore s3 = new TaskStore(file);
                    s3.Load();
                    int stWater = -1, stReport = -1;
                    foreach (TaskItem it in s3.Items)
                    {
                        if (it.Content == "喝水") stWater = it.Status;
                        if (it.Content == "交报告") stReport = it.Status;
                    }
                    storeOk = stWater == 1 && stReport == 2 && s3.Items.Count == 3 && s3.Items[2].Status == 2;
                }
                if (storeOk)
                {
                    TaskItem target = null;
                    foreach (TaskItem it in s2.Items) if (it.Content == "买牛奶") target = it;
                    if (target != null) s2.Remove(target);
                    s2.Save();
                    TaskStore s4 = new TaskStore(file);
                    s4.Load();
                    storeOk = s4.Items.Count == 2;
                    foreach (TaskItem it in s4.Items) if (it.Content == "买牛奶") storeOk = false;
                    // 文件应仍是 UTF-8 无 BOM，且可读
                    byte[] bytes = File.ReadAllBytes(file);
                    if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF) storeOk = false;
                }
                if (storeOk) pass++;
                else { fail++; Console.WriteLine("FAIL 存储往返"); }
            }
            catch (Exception ex)
            {
                fail++;
                Console.WriteLine("FAIL 存储测试异常: " + ex.Message);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }

            // 热键解析测试
            uint mo, vk;
            bool hk = Program.ParseHotkey("Ctrl+Alt+R", out mo, out vk) && mo == 0x3 && vk == 0x52;
            hk = hk && Program.ParseHotkey("win+shift+space", out mo, out vk) && mo == 0xC && vk == 0x20;
            hk = hk && !Program.ParseHotkey("R", out mo, out vk);
            if (hk) pass++;
            else { fail++; Console.WriteLine("FAIL 热键解析"); }

            Console.WriteLine("自检完成：通过 " + pass + "，失败 " + fail);
            return fail == 0 ? 0 : 1;
        }
    }
}
