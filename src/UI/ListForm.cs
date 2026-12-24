using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using QuickReminder.Core;

namespace QuickReminder.UI
{
    public class ListForm : Form
    {
        TrayHost host;
        TaskStore store;
        ListBox lst;
        Panel topPanel, bottom;
        TextBox addTxt;
        Button addBtn, btnToggle, btnSnooze1, btnSnooze2, btnDel, btnOpen, btnClose;
        Button btnViewAll, btnViewToday, btnViewSoon, btnViewOverdue;
        Font badgeFont, timeFont, strikeFont;
        TaskView view = TaskView.All;
        List<TaskItem> visible = new List<TaskItem>();

        public ListForm(TrayHost host, TaskStore store)
        {
            this.host = host;
            this.store = store;
            Text = "快速记录 · 待办与提醒";
            ClientSize = new Size(680, 470);
            MinimumSize = new Size(600, 400);
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = true;
            BackColor = Color.White;
            Font = new Font(Ui.FontName, 10F);
            KeyPreview = true;
            try { Icon = Program.AppIcon; } catch { }

            badgeFont = new Font(Ui.FontName, 8F);
            timeFont = new Font(Ui.FontName, 9.5F);
            strikeFont = new Font(Ui.FontName, 10.5F, FontStyle.Strikeout);

            lst = new ListBox();
            lst.Dock = DockStyle.Fill;
            lst.DrawMode = DrawMode.OwnerDrawFixed;
            lst.ItemHeight = 38;
            lst.BorderStyle = BorderStyle.None;
            lst.IntegralHeight = false;
            lst.SelectionMode = SelectionMode.One;
            lst.Font = new Font(Ui.FontName, 10.5F);
            lst.BackColor = Color.White;
            lst.HorizontalScrollbar = false;
            lst.DrawItem += Lst_DrawItem;
            lst.DoubleClick += delegate { ToggleSelected(); };
            lst.KeyDown += Lst_KeyDown;
            lst.Paint += delegate(object s, PaintEventArgs e)
            {
                if (visible.Count == 0)
                {
                    string empty = view == TaskView.All ? "暂无记录 · 在下方输入框记录第一条" : "当前视图暂无记录";
                    Rectangle r = new Rectangle(0, 28, lst.ClientSize.Width, 30);
                    TextRenderer.DrawText(e.Graphics, empty, lst.Font, r, Ui.TextFaint,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
            };

            topPanel = new Panel();
            topPanel.Dock = DockStyle.Top;
            topPanel.Height = 42;
            topPanel.BackColor = Color.FromArgb(248, 250, 252);
            topPanel.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Ui.Line))
                    e.Graphics.DrawLine(p, 0, topPanel.Height - 1, topPanel.Width, topPanel.Height - 1);
            };

            btnViewAll = MakeViewButton("全部", 12, delegate { SetView(TaskView.All); });
            btnViewToday = MakeViewButton("今天", 82, delegate { SetView(TaskView.Today); });
            btnViewSoon = MakeViewButton("即将到期", 152, delegate { SetView(TaskView.Upcoming); });
            btnViewOverdue = MakeViewButton("已逾期", 242, delegate { SetView(TaskView.Overdue); });
            topPanel.Controls.Add(btnViewAll);
            topPanel.Controls.Add(btnViewToday);
            topPanel.Controls.Add(btnViewSoon);
            topPanel.Controls.Add(btnViewOverdue);

            bottom = new Panel();
            bottom.Dock = DockStyle.Bottom;
            bottom.Height = 102;
            bottom.BackColor = Color.FromArgb(248, 250, 252);
            bottom.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Ui.Line))
                    e.Graphics.DrawLine(p, 0, 0, bottom.Width, 0);
            };

            addTxt = new TextBox();
            addTxt.BorderStyle = BorderStyle.FixedSingle;
            addTxt.Font = new Font(Ui.FontName, 10.5F);
            addTxt.ForeColor = Ui.TextMain;
            addTxt.Location = new Point(14, 13);
            addTxt.Height = 30;
            addTxt.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    AddFromInput();
                }
            };

            addBtn = Ui.PrimaryButton("添加");
            addBtn.Size = new Size(76, 30);
            addBtn.Click += delegate { AddFromInput(); };

            btnToggle = Ui.FlatButton("完成 / 恢复");
            btnToggle.Size = new Size(96, 30);
            btnToggle.Click += delegate { ToggleSelected(); };

            btnSnooze1 = Ui.FlatButton("延后 " + host.Config.SnoozeMinutes + " 分");
            btnSnooze1.Size = new Size(88, 30);
            btnSnooze1.Click += delegate { Snooze(TimeSpan.FromMinutes(host.Config.SnoozeMinutes)); };

            btnSnooze2 = Ui.FlatButton("延后 1 时");
            btnSnooze2.Size = new Size(84, 30);
            btnSnooze2.Click += delegate { Snooze(TimeSpan.FromHours(1)); };

            btnDel = Ui.FlatButton("删除");
            btnDel.Size = new Size(64, 30);
            btnDel.Click += delegate { DeleteSelected(); };

            btnOpen = Ui.FlatButton("打开文件");
            btnOpen.Size = new Size(84, 30);
            btnOpen.Click += delegate { host.OpenDataFile(); };

            btnClose = Ui.FlatButton("关闭");
            btnClose.Size = new Size(64, 30);
            btnClose.Click += delegate { Hide(); };

            bottom.Controls.Add(addTxt);
            bottom.Controls.Add(addBtn);
            bottom.Controls.Add(btnToggle);
            bottom.Controls.Add(btnSnooze1);
            bottom.Controls.Add(btnSnooze2);
            bottom.Controls.Add(btnDel);
            bottom.Controls.Add(btnOpen);
            bottom.Controls.Add(btnClose);

            bottom.Resize += delegate { LayoutBottom(); };

            Controls.Add(lst);
            Controls.Add(bottom);
            Controls.Add(topPanel);
            LayoutBottom();
            UpdateViewButtons();
        }

        Button MakeViewButton(string text, int x, EventHandler onClick)
        {
            Button b = Ui.FlatButton(text);
            b.Location = new Point(x, 8);
            b.Size = new Size(64, 26);
            b.Font = new Font(Ui.FontName, 9F);
            b.Click += onClick;
            if (text == "即将到期") b.Size = new Size(84, 26);
            return b;
        }

        void SetView(TaskView v)
        {
            view = v;
            RefreshList();
            UpdateViewButtons();
        }

        void UpdateViewButtons()
        {
            Button[] all = new Button[] { btnViewAll, btnViewToday, btnViewSoon, btnViewOverdue };
            TaskView[] views = new TaskView[] { TaskView.All, TaskView.Today, TaskView.Upcoming, TaskView.Overdue };
            for (int i = 0; i < all.Length; i++)
            {
                bool active = views[i] == view;
                all[i].BackColor = active ? Ui.Accent : Color.White;
                all[i].ForeColor = active ? Color.White : Ui.TextMain;
                all[i].FlatAppearance.MouseOverBackColor = active ? Ui.AccentDark : Color.FromArgb(241, 245, 249);
                all[i].FlatAppearance.MouseDownBackColor = active ? Color.FromArgb(55, 48, 163) : Color.FromArgb(226, 232, 240);
                all[i].Invalidate();
            }
        }

        void LayoutBottom()
        {
            int w = bottom.ClientSize.Width;
            int addBtnW = 76;
            addBtn.Location = new Point(w - 14 - addBtnW, 12);
            addTxt.Width = w - 14 - addBtnW - 10 - 14;
            addTxt.Location = new Point(14, 13);

            int y = 56;
            btnToggle.Location = new Point(14, y);
            btnSnooze1.Location = new Point(btnToggle.Right + 8, y);
            btnSnooze2.Location = new Point(btnSnooze1.Right + 8, y);
            btnDel.Location = new Point(btnSnooze2.Right + 8, y);

            btnClose.Location = new Point(w - 14 - btnClose.Width, y);
            btnOpen.Location = new Point(btnClose.Left - 8 - btnOpen.Width, y);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Ui.SetCue(addTxt, "快速添加：明天 9:00 交报告");
        }

        TaskItem SelectedItem()
        {
            int i = lst.SelectedIndex;
            if (i < 0 || i >= visible.Count) return null;
            return visible[i];
        }

        public void RefreshList()
        {
            visible = store.Filter(view, DateTime.Now);
            int sel = lst.SelectedIndex;
            lst.BeginUpdate();
            try
            {
                lst.Items.Clear();
                for (int i = 0; i < visible.Count; i++) lst.Items.Add("");
            }
            finally
            {
                lst.EndUpdate();
            }
            Text = "快速记录 · 待办与提醒 (" + visible.Count + ")";
            if (visible.Count == 0) return;
            if (sel < 0) sel = 0;
            if (sel >= visible.Count) sel = visible.Count - 1;
            lst.SelectedIndex = sel;
        }

        void AddFromInput()
        {
            string text = addTxt.Text.Trim();
            if (text.Length == 0) return;
            ParsedInput p = TimeParser.Parse(text, DateTime.Now);
            if (p.Content.Length == 0) return;
            store.Add(p.Content, p.Due);
            addTxt.Text = "";
            host.SaveStore();
        }

        void ToggleSelected()
        {
            TaskItem it = SelectedItem();
            if (it == null || it.Raw) return;
            if (it.Status == 2)
            {
                it.Status = 0;
            }
            else
            {
                TaskItem next = store.Complete(it, DateTime.Now);
                if (next != null)
                    host.Balloon("已生成下一次提醒 · " + next.Due.Value.ToString("yyyy-MM-dd HH:mm"), next.Content);
            }
            host.SaveStore();
        }

        void Snooze(TimeSpan span)
        {
            TaskItem it = SelectedItem();
            if (it == null || it.Raw) return;
            DateTime t = TimeParser.RoundToMinute(DateTime.Now.Add(span));
            it.Due = t;
            it.Status = 0;
            host.SaveStore();
            host.Balloon("已延后到 " + t.ToString("MM-dd HH:mm"), it.Content);
        }

        void DeleteSelected()
        {
            TaskItem it = SelectedItem();
            if (it == null) return;
            DialogResult r = MessageBox.Show(this, "删除这条记录？\n\n" + it.DisplayText, "快速记录",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (r != DialogResult.Yes) return;
            store.Remove(it);
            host.SaveStore();
            RefreshList();
        }

        void Lst_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Delete)
            {
                e.SuppressKeyPress = true;
                DeleteSelected();
            }
            else if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                ToggleSelected();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                Hide();
            }
            else if (e.Control && e.KeyCode == Keys.N)
            {
                addTxt.Focus();
                addTxt.SelectAll();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            base.OnFormClosing(e);
        }

        void Lst_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= visible.Count) return;
            TaskItem it = visible[e.Index];
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            bool done = it.Status == 2;
            DateTime now = DateTime.Now;

            using (SolidBrush bg = new SolidBrush(selected ? Color.FromArgb(238, 242, 255) : Color.White))
                e.Graphics.FillRectangle(bg, e.Bounds);

            string badge;
            Color badgeBg, badgeFg;
            if (done)
            {
                badge = "已完成";
                badgeBg = Color.FromArgb(241, 245, 249);
                badgeFg = Color.FromArgb(148, 163, 184);
            }
            else if (it.Status == 1)
            {
                badge = "已提醒";
                badgeBg = Color.FromArgb(254, 243, 199);
                badgeFg = Color.FromArgb(180, 83, 9);
            }
            else if (!it.Due.HasValue)
            {
                badge = "随记";
                badgeBg = Color.FromArgb(241, 245, 249);
                badgeFg = Color.FromArgb(71, 85, 105);
            }
            else if (it.Due.Value <= now)
            {
                badge = "已超时";
                badgeBg = Color.FromArgb(254, 226, 226);
                badgeFg = Color.FromArgb(185, 28, 28);
            }
            else
            {
                badge = "待提醒";
                badgeBg = Color.FromArgb(224, 231, 255);
                badgeFg = Color.FromArgb(67, 56, 202);
            }

            Rectangle br = new Rectangle(10, e.Bounds.Y + (e.Bounds.Height - 20) / 2, 58, 20);
            SmoothingMode old = e.Graphics.SmoothingMode;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath gp = Ui.RoundRect(br, 6))
            using (SolidBrush b1 = new SolidBrush(badgeBg))
                e.Graphics.FillPath(b1, gp);
            e.Graphics.SmoothingMode = old;
            TextRenderer.DrawText(e.Graphics, badge, badgeFont, br, badgeFg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            string timeText;
            Color timeColor;
            if (it.Due.HasValue)
            {
                timeText = it.Due.Value.Year == now.Year
                    ? it.Due.Value.ToString("MM-dd HH:mm")
                    : it.Due.Value.ToString("yyyy-MM-dd HH:mm");
                if (done) timeColor = Ui.TextFaint;
                else if (it.Status == 0 && it.Due.Value <= now) timeColor = Color.FromArgb(185, 28, 28);
                else timeColor = Color.FromArgb(51, 65, 85);
            }
            else
            {
                timeText = "—";
                timeColor = Ui.TextFaint;
            }
            Rectangle tr = new Rectangle(78, e.Bounds.Y, 128, e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, timeText, timeFont, tr, timeColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            Rectangle cr = new Rectangle(210, e.Bounds.Y, e.Bounds.Width - 210 - 10, e.Bounds.Height);
            Font cf = done ? strikeFont : lst.Font;
            Color cc = done ? Ui.TextFaint : Ui.TextMain;
            TextRenderer.DrawText(e.Graphics, it.DisplayText, cf, cr, cc,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (badgeFont != null) badgeFont.Dispose();
                if (timeFont != null) timeFont.Dispose();
                if (strikeFont != null) strikeFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
