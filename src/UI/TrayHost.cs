using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using QuickReminder.Core;

namespace QuickReminder.UI
{
    public class TrayHost : Form, ILocalNotifier
    {
        const int HOTKEY_ID = 0x51A1;
        const int WM_HOTKEY = 0x0312;

        Config cfg;
        TaskStore store;
        NotifyIcon ni;
        ContextMenuStrip menu;
        System.Windows.Forms.Timer timer;
        QuickAddForm quick;
        ListForm list;
        ReminderPopup popup;
        NotificationSink sink;
        ToolStripMenuItem autoItem;
        EventWaitHandle showEvent;
        bool hotOk;
        bool signalStarted;
        bool inTick;

        public Config Config
        {
            get { return cfg; }
        }

        public TrayHost()
        {
            cfg = Config.Load();
            Ui.ApplyTheme(cfg.Theme);
            Log.Init(cfg.LogEnabled, Path.Combine(Config.ExeDir, "QuickReminder.log"));
            Log.Info("startup", "version=" + BuildInfo.Version + " hotkey=" + cfg.Hotkey + " webhook=" + (WebhookNotifier.IsEnabled(cfg) ? "on" : "off"));
            UpgradeBackup.CheckAndBackup(cfg.DataPath, BuildInfo.Version);
            try
            {
                string bdir = Path.Combine(Path.GetDirectoryName(cfg.DataPath), "backups");
                BackupManager.BackupFile(cfg.DataPath, bdir, BackupManager.DefaultKeep);
            }
            catch { }
            store = new TaskStore(cfg.DataPath);
            store.Load();
            sink = new NotificationSink(cfg, this);
            AutoStart.Set(cfg.AutoStart);

            ShowInTaskbar = false;
            FormBorderStyle = FormBorderStyle.FixedToolWindow;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(-2000, -2000);
            Size = new Size(1, 1);
            try { Icon = Program.AppIcon; } catch { }

            timer = new System.Windows.Forms.Timer();
            timer.Interval = 2000;
            timer.Tick += delegate { OnTick(); };

            InitTray();
        }

        protected override void SetVisibleCore(bool value)
        {
            if (!IsHandleCreated) CreateHandle();
            base.SetVisibleCore(false);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            RegisterHotkey();
            timer.Start();
            StartSignalThread();
        }

        void InitTray()
        {
            menu = new ContextMenuStrip();
            menu.Font = new Font(Ui.FontName, 9.5F);

            ToolStripMenuItem miAdd = new ToolStripMenuItem("快速记录");
            miAdd.Font = new Font(menu.Font, FontStyle.Bold);
            miAdd.ShortcutKeyDisplayString = cfg.Hotkey;
            miAdd.Click += delegate { ShowQuickAdd(); };

            ToolStripMenuItem miList = new ToolStripMenuItem("查看全部");
            miList.Click += delegate { ShowList(); };

            ToolStripMenuItem miOpen = new ToolStripMenuItem("打开记录文件");
            miOpen.Click += delegate { OpenDataFile(); };

            autoItem = new ToolStripMenuItem("开机自启");
            autoItem.Checked = cfg.AutoStart;
            autoItem.Click += delegate { ToggleAutoStart(); };

            ToolStripMenuItem miExit = new ToolStripMenuItem("退出");
            miExit.Click += delegate { ExitApp(); };

            menu.Items.Add(miAdd);
            menu.Items.Add(miList);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(miOpen);
            menu.Items.Add(autoItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(miExit);

            ni = new NotifyIcon();
            ni.Icon = Program.AppIcon;
            ni.Text = "快速记录与提醒 · " + cfg.Hotkey;
            ni.ContextMenuStrip = menu;
            ni.Visible = true;
            ni.BalloonTipClicked += delegate { ShowList(); };
            ni.MouseClick += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) ShowQuickAdd();
            };
        }

        void RegisterHotkey()
        {
            uint mods, vk;
            if (!Program.ParseHotkey(cfg.Hotkey, out mods, out vk))
            {
                Balloon("热键配置无效", "请在 config.ini 中把 hotkey 改为类似 Ctrl+Alt+R 的写法");
                return;
            }
            hotOk = Program.RegisterHotKey(Handle, HOTKEY_ID, mods | 0x4000, vk);
            if (!hotOk)
            {
                Balloon("热键被占用", cfg.Hotkey + " 注册失败，可点击托盘图标或修改 config.ini 中的 hotkey");
            }
        }

        void StartSignalThread()
        {
            if (signalStarted) return;
            signalStarted = true;
            try
            {
                showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\QuickReminder.ShowQuickAdd");
                Thread th = new Thread(delegate()
                {
                    while (true)
                    {
                        try
                        {
                            if (!showEvent.WaitOne()) continue;
                            if (IsDisposed) break;
                            BeginInvoke(new Action(ShowQuickAdd));
                        }
                        catch { break; }
                    }
                });
                th.IsBackground = true;
                th.Start();
            }
            catch { }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY && m.WParam.ToInt64() == HOTKEY_ID)
            {
                ShowQuickAdd();
                return;
            }
            base.WndProc(ref m);
        }

        public void ShowQuickAdd()
        {
            if (quick == null || quick.IsDisposed)
            {
                quick = new QuickAddForm();
                quick.Submitted += SubmitQuick;
            }
            quick.Popup();
        }

        public void ShowList()
        {
            if (list == null || list.IsDisposed) list = new ListForm(this, store);
            store.Load();
            list.RefreshList();
            list.Show();
            if (list.WindowState == FormWindowState.Minimized) list.WindowState = FormWindowState.Normal;
            list.Activate();
            list.BringToFront();
        }

        void SubmitQuick(string text)
        {
            ParsedInput p = TimeParser.Parse(text, DateTime.Now);
            if (p.Content.Length == 0) return;
            store.Add(p.Content, p.Due);
            SaveStore();
            Log.Info("quick_add", "confidence=" + p.Confidence + " due=" + (p.Due.HasValue ? p.Due.Value.ToString("yyyy-MM-dd HH:mm") : "none"));
            if (p.Due.HasValue)
                Balloon("提醒已设定 · " + TimeParser.DescribeDue(p.Due.Value, DateTime.Now), p.Content);
            else
                Balloon("已记录", p.Content);
        }

        public void SaveStore()
        {
            store.Save();
            RefreshListIfOpen();
        }

        public void ReloadAfterThemeChange()
        {
            Ui.ApplyTheme(cfg.Theme);
            if (quick != null) { try { quick.Dispose(); } catch { } quick = null; }
            if (popup != null) { try { popup.Dispose(); } catch { } popup = null; }
            if (list != null) { try { list.Dispose(); } catch { } list = null; }
            ShowList();
        }

        void RefreshListIfOpen()
        {
            if (list != null && !list.IsDisposed && list.Visible) list.RefreshList();
        }

        public void Balloon(string title, string text)
        {
            try
            {
                if (title == null) title = "";
                if (text == null) text = "";
                if (title.Length > 60) title = title.Substring(0, 60);
                if (text.Length > 240) text = text.Substring(0, 237) + "...";
                ni.ShowBalloonTip(7000, title, text, ToolTipIcon.Info);
            }
            catch { }
        }

        public void NotifyLocal(string title, string text)
        {
            Balloon(title, text);
            ShowPopup(title, text);
        }

        void ShowPopup(string title, string text)
        {
            try
            {
                if (popup == null || popup.IsDisposed) popup = new ReminderPopup();
                popup.ShowReminder(title, text, ShowList);
            }
            catch { }
        }

        public void OpenDataFile()
        {
            try
            {
                if (!File.Exists(store.FilePath)) store.Save();
                Process.Start(store.FilePath);
            }
            catch (Exception ex)
            {
                Balloon("无法打开记录文件", ex.Message);
            }
        }

        void ToggleAutoStart()
        {
            cfg.AutoStart = !cfg.AutoStart;
            AutoStart.Set(cfg.AutoStart);
            cfg.Save();
            autoItem.Checked = cfg.AutoStart;
            Balloon(cfg.AutoStart ? "开机自启已开启" : "开机自启已关闭", cfg.AutoStart ? "下次登录 Windows 后自动在托盘运行" : "");
        }

        void ExitApp()
        {
            ni.Visible = false;
            if (showEvent != null)
            {
                try { showEvent.Set(); } catch { }
            }
            Application.Exit();
        }

        void OnTick()
        {
            if (inTick) return;
            inTick = true;
            try
            {
                DateTime w = File.Exists(store.FilePath) ? File.GetLastWriteTimeUtc(store.FilePath) : DateTime.MinValue;
                if (w != store.LastWriteUtc)
                {
                    store.Load();
                    RefreshListIfOpen();
                }

                DateTime now = DateTime.Now;
                List<TaskItem> due = new List<TaskItem>();
                foreach (TaskItem it in store.Items)
                {
                    if (it.Status == 0 && it.Due.HasValue && it.Due.Value <= now) due.Add(it);
                }
                if (due.Count == 0) return;

                foreach (TaskItem it in due) it.Status = 1;
                store.Save();
                RefreshListIfOpen();

                string title, text;
                if (due.Count == 1)
                {
                    TaskItem it = due[0];
                    title = "提醒：" + it.Content;
                    text = it.Due.Value.ToString("MM-dd HH:mm") + " · 点击查看全部";
                }
                else
                {
                    StringBuilder sb = new StringBuilder();
                    for (int i = 0; i < due.Count && i < 3; i++)
                    {
                        if (i > 0) sb.Append("；");
                        sb.Append(due[i].Content);
                    }
                    if (due.Count > 3) sb.Append(" 等 " + due.Count + " 条");
                    title = "有 " + due.Count + " 条提醒到期";
                    text = sb.ToString();
                }
                Log.Info("reminder_due", "count=" + due.Count);
                sink.Notify(title, text);
            }
            catch (Exception ex)
            {
                Log.Error("tick_failed", "", ex);
                Debug.WriteLine(ex);
            }
            finally
            {
                inTick = false;
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            try { if (hotOk) Program.UnregisterHotKey(Handle, HOTKEY_ID); } catch { }
            try { if (timer != null) timer.Dispose(); } catch { }
            try { if (ni != null) { ni.Visible = false; ni.Dispose(); } } catch { }
            try { if (menu != null) menu.Dispose(); } catch { }
            try { if (showEvent != null) showEvent.Dispose(); } catch { }
            base.OnFormClosed(e);
        }
    }
}
