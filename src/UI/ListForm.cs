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
        BufferedListBox lst;
        Panel topPanel, bottom, advPanel, searchFrame, addFrame;
        TextBox addTxt, searchTxt, advTags, advNote;
        Label lblTitle, lblSummary, lblStatus, lblList, lblPriority, lblRepeat, lblIcon, lblTags, lblNote, filterHint;
        UiComboBox listFilter, tagFilter, sortCombo;
        UiComboBox advList, advPriority, advRepeat, advIcon;
        Button addBtn, btnToggle, btnSnooze1, btnSnooze2, btnEdit, btnDel, btnUndo;
        Button btnIndent, btnOutdent, btnMore, btnOpen, btnClose, btnManage;
        Button btnViewAll, btnViewToday, btnViewSoon, btnViewOverdue;
        Font badgeFont, timeFont, titleFont, strikeFont, metaFont, summaryFont, titleBigFont;
        Timer statusTimer;
        TaskView view = TaskView.All;
        List<TaskItem> visible = new List<TaskItem>();
        UndoEntry lastUndo;
        DateTime? filterFrom;
        DateTime? filterTo;
        bool? filterCompleted;
        bool showAdvanced;
        bool rebuildingFilters;
        TaskItem dragSrc;
        Point dragStart;
        int dropIndex = -1;
        bool dragAsChild;
        int hoverIndex = -1;

        static readonly string[] PriorityLabels = new string[] { "普通", "高", "低" };
        static readonly string[] PriorityValues = new string[] { "normal", "high", "low" };
        static readonly string[] IconLabels = new string[] { "无图标", "星标", "旗标", "日历", "时钟", "清单", "爱心", "书本", "购物", "家", "工作", "邮件", "电话", "灵感", "吃药", "备注" };
        static readonly string[] IconValues = new string[] { "", "star", "flag", "calendar", "clock", "list", "heart", "book", "cart", "home", "work", "mail", "phone", "bulb", "pill", "note" };
        const string DefaultHint = "双击完成 · F2 编辑 · 拖到行首设为子任务，拖到空白处设为主任务";

        class BufferedListBox : ListBox
        {
            public BufferedListBox()
            {
                DoubleBuffered = true;
                SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            }
        }

        public ListForm(TrayHost host, TaskStore store)
        {
            this.host = host;
            this.store = store;
            Ui.EnsureInit(host.Config);
            Text = "快速记录 · 待办与提醒";
            ClientSize = new Size(920, 660);
            MinimumSize = new Size(880, 560);
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = true;
            BackColor = Ui.Bg;
            ForeColor = Ui.TextMain;
            Font = Ui.Font(10F);
            KeyPreview = true;
            try { Icon = Program.AppIcon; } catch { }

            badgeFont = Ui.Font(8F);
            timeFont = Ui.Font(9F);
            titleFont = Ui.Font(10.5F);
            strikeFont = Ui.Font(10.5F, FontStyle.Strikeout);
            metaFont = Ui.Font(8.5F);
            summaryFont = Ui.Font(9F);
            titleBigFont = Ui.Font(15F, FontStyle.Bold);

            lst = new BufferedListBox();
            lst.Dock = DockStyle.Fill;
            lst.DrawMode = DrawMode.OwnerDrawFixed;
            lst.ItemHeight = 60;
            lst.BorderStyle = BorderStyle.None;
            lst.IntegralHeight = false;
            lst.SelectionMode = SelectionMode.One;
            lst.Font = titleFont;
            lst.BackColor = Ui.Bg;
            lst.ForeColor = Ui.TextMain;
            lst.HorizontalScrollbar = false;
            lst.AllowDrop = true;
            lst.DrawItem += Lst_DrawItem;
            lst.DoubleClick += delegate { ToggleSelected(); };
            lst.KeyDown += Lst_KeyDown;
            lst.MouseDown += Lst_MouseDown;
            lst.MouseMove += Lst_MouseMove;
            lst.MouseLeave += delegate
            {
                if (hoverIndex != -1) { int old = hoverIndex; hoverIndex = -1; InvalidateRow(old); }
            };
            lst.MouseWheel += delegate { BeginInvoke(new Action(UpdateHoverFromPointer)); };
            lst.MouseClick += Lst_MouseClick;
            lst.DragEnter += delegate(object s, DragEventArgs e) { e.Effect = DragDropEffects.Move; };
            lst.DragOver += Lst_DragOver;
            lst.DragLeave += delegate(object s, EventArgs e)
            {
                int old = dropIndex;
                dropIndex = -1;
                dragSrc = null;
                InvalidateRow(old);
            };
            lst.DragDrop += Lst_DragDrop;
            lst.Paint += Lst_PaintEmpty;

            topPanel = new Panel();
            topPanel.Dock = DockStyle.Top;
            topPanel.Height = 142;
            topPanel.BackColor = Ui.Surface;
            topPanel.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Ui.Border))
                    e.Graphics.DrawLine(p, 0, topPanel.Height - 1, topPanel.Width, topPanel.Height - 1);
            };

            lblTitle = new Label();
            lblTitle.AutoSize = false;
            lblTitle.Text = "任务";
            lblTitle.Font = titleBigFont;
            lblTitle.ForeColor = Ui.TextMain;
            lblTitle.BackColor = Ui.Surface;
            lblTitle.Location = new Point(20, 14);
            lblTitle.Size = new Size(64, 32);
            lblTitle.TextAlign = ContentAlignment.MiddleLeft;
            topPanel.Controls.Add(lblTitle);

            lblSummary = new Label();
            lblSummary.AutoSize = false;
            lblSummary.Font = summaryFont;
            lblSummary.ForeColor = Ui.TextFaint;
            lblSummary.BackColor = Ui.Surface;
            lblSummary.Location = new Point(92, 18);
            lblSummary.Size = new Size(320, 24);
            lblSummary.TextAlign = ContentAlignment.MiddleLeft;
            topPanel.Controls.Add(lblSummary);

            btnManage = Ui.FlatButton("管理");
            btnManage.Size = new Size(72, 32);
            btnManage.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnManage.Click += delegate { OpenManage(); };
            topPanel.Controls.Add(btnManage);

            btnViewAll = MakeViewButton("全部", 20, 64, delegate { SetView(TaskView.All); });
            btnViewToday = MakeViewButton("今天", 90, 64, delegate { SetView(TaskView.Today); });
            btnViewSoon = MakeViewButton("即将到期", 160, 88, delegate { SetView(TaskView.Upcoming); });
            btnViewOverdue = MakeViewButton("已逾期", 254, 76, delegate { SetView(TaskView.Overdue); });
            topPanel.Controls.Add(btnViewAll);
            topPanel.Controls.Add(btnViewToday);
            topPanel.Controls.Add(btnViewSoon);
            topPanel.Controls.Add(btnViewOverdue);

            searchTxt = new TextBox();
            searchTxt.BorderStyle = BorderStyle.None;
            searchTxt.Font = Ui.Font(9.5F);
            Ui.StyleInput(searchTxt);
            searchFrame = WrapInput(searchTxt, 170, 34);
            searchFrame.Location = new Point(20, 96);
            searchTxt.TextChanged += delegate { RefreshList(); };
            topPanel.Controls.Add(searchFrame);

            listFilter = MakeCombo(206, 118);
            listFilter.SelectedIndexChanged += delegate { if (!rebuildingFilters) RefreshList(); };
            topPanel.Controls.Add(listFilter);

            tagFilter = MakeCombo(340, 112);
            tagFilter.SelectedIndexChanged += delegate { if (!rebuildingFilters) RefreshList(); };
            topPanel.Controls.Add(tagFilter);

            sortCombo = MakeCombo(468, 122);
            sortCombo.Items.AddRange(new object[] { "默认排序", "按提醒时间", "按优先级", "按标题" });
            sortCombo.SelectedIndex = 0;
            sortCombo.SelectedIndexChanged += delegate { if (!rebuildingFilters) RefreshList(); };
            topPanel.Controls.Add(sortCombo);

            filterHint = new Label();
            filterHint.AutoSize = false;
            filterHint.Font = Ui.Font(8.5F);
            filterHint.ForeColor = Ui.TextFaint;
            filterHint.BackColor = Ui.Surface;
            filterHint.TextAlign = ContentAlignment.MiddleRight;
            filterHint.Text = "搜索标题 / 标签 / 备注 / 清单";
            filterHint.Size = new Size(220, 24);
            filterHint.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            topPanel.Controls.Add(filterHint);
            topPanel.Resize += delegate
            {
                btnManage.Left = topPanel.ClientSize.Width - 20 - btnManage.Width;
                btnManage.Top = 16;
                filterHint.Left = btnManage.Left - 16 - filterHint.Width;
                filterHint.Top = 100;
            };
            topPanel.Resize += delegate { LayoutSearchRow(); };

            bottom = new Panel();
            bottom.Dock = DockStyle.Bottom;
            bottom.BackColor = Ui.Surface;
            bottom.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Ui.Border))
                    e.Graphics.DrawLine(p, 0, 0, bottom.Width, 0);
            };

            addTxt = new TextBox();
            addTxt.BorderStyle = BorderStyle.None;
            addTxt.Font = Ui.Font(10.5F);
            Ui.StyleInput(addTxt);
            addTxt.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    AddFromInput();
                }
            };
            addFrame = WrapInput(addTxt, 300, 38);
            bottom.Controls.Add(addFrame);

            addBtn = Ui.PrimaryButton("添加");
            addBtn.Size = new Size(80, 38);
            addBtn.Click += delegate { AddFromInput(); };

            btnMore = Ui.FlatButton("更多选项");
            btnMore.Size = new Size(92, 38);
            btnMore.Click += delegate
            {
                showAdvanced = !showAdvanced;
                btnMore.Text = showAdvanced ? "收起选项" : "更多选项";
                advPanel.Visible = showAdvanced;
                LayoutBottom();
            };

            advPanel = new Panel();
            advPanel.BackColor = Ui.Surface;
            advPanel.Visible = false;

            advList = MakeCombo(0, 96);
            advList.DropDownStyle = ComboBoxStyle.DropDown;
            advList.Items.Add("收件箱");
            advList.Text = "收件箱";
            advPanel.Controls.Add(advList);

            advPriority = MakeCombo(0, 68);
            advPriority.DropDownStyle = ComboBoxStyle.DropDownList;
            advPriority.Items.AddRange(PriorityLabels);
            advPriority.SelectedIndex = 0;
            advPanel.Controls.Add(advPriority);

            advRepeat = MakeCombo(0, 122);
            advRepeat.DropDownStyle = ComboBoxStyle.DropDown;
            advRepeat.Items.AddRange(new object[] { "不重复", "@daily 每天", "@weekly 每周", "@monthly 每月" });
            advRepeat.Text = "不重复";
            advPanel.Controls.Add(advRepeat);

            advIcon = MakeCombo(0, 90);
            advIcon.DropDownStyle = ComboBoxStyle.DropDownList;
            advIcon.Items.AddRange(IconLabels);
            advIcon.SelectedIndex = 0;
            advPanel.Controls.Add(advIcon);

            advTags = new TextBox();
            advTags.BorderStyle = BorderStyle.FixedSingle;
            advTags.Font = Ui.Font(9F);
            Ui.StyleInput(advTags);
            advTags.Width = 96;
            advTags.Height = 24;
            advPanel.Controls.Add(advTags);

            advNote = new TextBox();
            advNote.BorderStyle = BorderStyle.FixedSingle;
            advNote.Font = Ui.Font(9F);
            Ui.StyleInput(advNote);
            advNote.Height = 24;
            advPanel.Controls.Add(advNote);

            lblList = MakeFieldLabel("清单");
            lblPriority = MakeFieldLabel("优先级");
            lblRepeat = MakeFieldLabel("重复");
            lblIcon = MakeFieldLabel("图标");
            lblTags = MakeFieldLabel("标签");
            lblNote = MakeFieldLabel("备注");
            advPanel.Controls.Add(lblList);
            advPanel.Controls.Add(lblPriority);
            advPanel.Controls.Add(lblRepeat);
            advPanel.Controls.Add(lblIcon);
            advPanel.Controls.Add(lblTags);
            advPanel.Controls.Add(lblNote);

            btnToggle = Ui.FlatButton("完成 / 恢复");
            btnToggle.Size = new Size(96, 32);
            btnToggle.Click += delegate { ToggleSelected(); };

            btnSnooze1 = Ui.FlatButton("延后 " + host.Config.SnoozeMinutes + " 分");
            btnSnooze1.Size = new Size(84, 32);
            btnSnooze1.Click += delegate { Snooze(TimeSpan.FromMinutes(host.Config.SnoozeMinutes)); };

            btnSnooze2 = Ui.FlatButton("延后 1 时");
            btnSnooze2.Size = new Size(80, 32);
            btnSnooze2.Click += delegate { Snooze(TimeSpan.FromHours(1)); };

            btnEdit = Ui.FlatButton("编辑");
            btnEdit.Size = new Size(58, 32);
            btnEdit.Click += delegate { EditSelected(); };

            btnIndent = Ui.FlatButton("子任务");
            btnIndent.Size = new Size(64, 32);
            btnIndent.Click += delegate { IndentSelected(); };

            btnOutdent = Ui.FlatButton("取消子任务");
            btnOutdent.Size = new Size(82, 32);
            btnOutdent.Click += delegate { OutdentSelected(); };

            btnDel = Ui.DangerButton("删除");
            btnDel.Size = new Size(58, 32);
            btnDel.Click += delegate { DeleteSelected(); };

            btnUndo = Ui.FlatButton("撤销");
            btnUndo.Size = new Size(58, 32);
            btnUndo.Enabled = false;
            btnUndo.Click += delegate { UndoLast(); };

            btnOpen = Ui.FlatButton("打开文件");
            btnOpen.Size = new Size(84, 32);
            btnOpen.Click += delegate { host.OpenDataFile(); };

            btnClose = Ui.FlatButton("关闭");
            btnClose.Size = new Size(64, 32);
            btnClose.Click += delegate { Hide(); };

            lblStatus = new Label();
            lblStatus.AutoSize = false;
            lblStatus.AutoEllipsis = true;
            lblStatus.ForeColor = Ui.TextFaint;
            lblStatus.BackColor = Ui.Surface;
            lblStatus.Font = Ui.Font(8.5F);
            lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            lblStatus.Text = DefaultHint;
            bottom.Controls.Add(lblStatus);

            bottom.Controls.Add(addFrame);
            bottom.Controls.Add(addBtn);
            bottom.Controls.Add(btnMore);
            bottom.Controls.Add(advPanel);
            bottom.Controls.Add(btnToggle);
            bottom.Controls.Add(btnSnooze1);
            bottom.Controls.Add(btnSnooze2);
            bottom.Controls.Add(btnEdit);
            bottom.Controls.Add(btnIndent);
            bottom.Controls.Add(btnOutdent);
            bottom.Controls.Add(btnDel);
            bottom.Controls.Add(btnUndo);
            bottom.Controls.Add(btnOpen);
            bottom.Controls.Add(btnClose);

            bottom.Resize += delegate { LayoutBottom(); };

            statusTimer = new Timer();
            statusTimer.Interval = 8000;
            statusTimer.Tick += delegate
            {
                statusTimer.Stop();
                lblStatus.Text = DefaultHint;
                lblStatus.ForeColor = Ui.TextFaint;
            };

            Controls.Add(lst);
            Controls.Add(bottom);
            Controls.Add(topPanel);
            LayoutBottom();
            UpdateViewButtons();
            RebuildFilterControls();
        }

        Panel WrapInput(TextBox tb, int width, int height)
        {
            Panel p = new Panel();
            p.BackColor = Ui.Surface;
            p.Size = new Size(width, height);
            p.Padding = new Padding(1);
            Ui.EnableDoubleBuffer(p);
            p.Controls.Add(tb);
            p.Paint += delegate(object s, PaintEventArgs e)
            {
                using (SolidBrush b = new SolidBrush(Ui.Surface))
                    e.Graphics.FillRectangle(b, p.ClientRectangle);
                Color border = tb.Focused ? Ui.Accent : Ui.Border;
                Ui.DrawCard(e.Graphics, new Rectangle(0, 0, p.Width - 1, p.Height - 1), Ui.InputBg, border, 8);
            };
            p.Resize += delegate
            {
                int th = tb.PreferredHeight;
                if (th <= 0) th = 20;
                tb.SetBounds(10, Math.Max(4, (p.Height - th) / 2), Math.Max(10, p.Width - 20), th);
            };
            tb.Enter += delegate { p.Invalidate(); };
            tb.Leave += delegate { p.Invalidate(); };
            return p;
        }

        Label MakeFieldLabel(string text)
        {
            Label l = new Label();
            l.AutoSize = true;
            l.Text = text;
            l.ForeColor = Ui.TextSub;
            l.BackColor = Ui.Surface;
            l.Font = Ui.Font(8.5F);
            return l;
        }

        UiComboBox MakeCombo(int x, int width)
        {
            UiComboBox c = new UiComboBox();
            c.DropDownStyle = ComboBoxStyle.DropDownList;
            c.Font = Ui.Font(9.5F);
            c.Location = new Point(x, 102);
            c.Width = width;
            return c;
        }

        Button MakeViewButton(string text, int x, int width, EventHandler onClick)
        {
            Button b = Ui.FlatButton(text);
            b.Location = new Point(x, 54);
            b.Size = new Size(width, 30);
            b.Font = Ui.Font(9.5F);
            b.Click += onClick;
            return b;
        }

        void LayoutSearchRow()
        {
            if (filterHint == null) return;
            int right = topPanel.ClientSize.Width - 20;
            filterHint.Left = Math.Max(600, right - filterHint.Width);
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
                Ui.SetSelected(all[i], views[i] == view);
        }

        void LayoutBottom()
        {
            int w = bottom.ClientSize.Width;
            int margin = 20;
            int moreW = 92;
            int addW = 80;
            int formW = Math.Max(240, w - margin * 2);
            btnMore.Location = new Point(w - margin - moreW, 16);
            btnMore.Size = new Size(moreW, 38);
            addBtn.Location = new Point(btnMore.Left - 8 - addW, 16);
            addBtn.Size = new Size(addW, 38);
            addFrame.Location = new Point(margin, 16);
            addFrame.Size = new Size(Math.Max(160, addBtn.Left - 8 - margin), 38);
            LayoutInputFrame(addFrame, addTxt);

            int advTop = 62;
            if (showAdvanced)
            {
                advPanel.Location = new Point(margin, advTop);
                advPanel.Size = new Size(w - margin * 2, 78);
                int x = 4;
                x = PlaceField(lblList, advList, x, 14, 140);
                x = PlaceField(lblPriority, advPriority, x, 14, 100);
                x = PlaceField(lblRepeat, advRepeat, x, 14, 140);
                x = PlaceField(lblIcon, advIcon, x, 14, 110);
                x = 4;
                x = PlaceField(lblTags, advTags, x, 50, 180);
                lblNote.Location = new Point(x, 50);
                int nx = x + lblNote.Width + 6;
                advNote.Location = new Point(nx, 48);
                advNote.Width = Math.Max(120, advPanel.Width - nx - 4);
            }

            int y = showAdvanced ? 150 : 68;
            int x2 = margin;
            PlaceAction(btnToggle, ref x2, y, 96);
            PlaceAction(btnSnooze1, ref x2, y, 84);
            PlaceAction(btnSnooze2, ref x2, y, 80);
            PlaceAction(btnEdit, ref x2, y, 58);
            PlaceAction(btnIndent, ref x2, y, 64);
            PlaceAction(btnOutdent, ref x2, y, 82);
            PlaceAction(btnDel, ref x2, y, 58);
            PlaceAction(btnUndo, ref x2, y, 58);

            btnClose.Location = new Point(w - margin - btnClose.Width, y);
            btnClose.Size = new Size(64, 32);
            btnOpen.Location = new Point(btnClose.Left - 6 - btnOpen.Width, y);
            btnOpen.Size = new Size(84, 32);

            int statusY = y + 40;
            lblStatus.Location = new Point(margin, statusY);
            lblStatus.Width = w - margin * 2;
            lblStatus.Height = 20;
            bottom.Height = statusY + 30;
            topPanel.Height = 142;
        }

        void PlaceAction(Button b, ref int x, int y, int width)
        {
            b.Location = new Point(x, y);
            b.Size = new Size(width, 32);
            x += width + 6;
        }

        void LayoutInputFrame(Panel frame, TextBox tb)
        {
            int th = tb.PreferredHeight;
            if (th <= 0) th = 20;
            tb.SetBounds(10, Math.Max(4, (frame.Height - th) / 2), Math.Max(10, frame.Width - 20), th);
        }

        int PlaceField(Label label, Control field, int x, int labelY, int width)
        {
            label.Location = new Point(x, labelY);
            int lx = x + label.Width + 6;
            int fieldY = labelY - 4;
            if (field is TextBox) fieldY = labelY - 2;
            field.Location = new Point(lx, fieldY);
            field.Width = width;
            return lx + width + 14;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Ui.SetCue(addTxt, "快速添加：明天 9:00 交报告  或  买牛奶 #生活 !high +购物");
            Ui.SetCue(searchTxt, "搜索任务");
            Ui.SetCue(advTags, "空格分隔");
            Ui.SetCue(advNote, "备注...");
            LayoutBottom();
        }

        public void RebuildFilterControls()
        {
            rebuildingFilters = true;
            try
            {
                string curList = listFilter.SelectedItem as string;
                listFilter.Items.Clear();
                listFilter.Items.Add("全部清单");
                listFilter.Items.Add("收件箱");
                foreach (string l in store.GetLists()) listFilter.Items.Add(l);
                int li = 0;
                if (curList != null)
                {
                    int found = listFilter.Items.IndexOf(curList);
                    if (found >= 0) li = found;
                }
                if (li < listFilter.Items.Count) listFilter.SelectedIndex = li;

                string curTag = tagFilter.SelectedItem as string;
                tagFilter.Items.Clear();
                tagFilter.Items.Add("全部标签");
                foreach (string t in store.GetAllTags()) tagFilter.Items.Add(t);
                int ti = 0;
                if (curTag != null)
                {
                    int found = tagFilter.Items.IndexOf(curTag);
                    if (found >= 0) ti = found;
                }
                if (ti < tagFilter.Items.Count) tagFilter.SelectedIndex = ti;

                string curAdv = advList.Text;
                advList.Items.Clear();
                advList.Items.Add("收件箱");
                foreach (string l in store.GetLists()) advList.Items.Add(l);
                if (!string.IsNullOrEmpty(curAdv)) advList.Text = curAdv;
                else advList.Text = "收件箱";
            }
            finally
            {
                rebuildingFilters = false;
            }
        }

        TaskItem SelectedItem()
        {
            int i = lst.SelectedIndex;
            if (i < 0 || i >= visible.Count) return null;
            return visible[i];
        }

        public void RefreshList()
        {
            TaskItem selItem = SelectedItem();
            RebuildFilterControls();
            TaskQuery q = new TaskQuery();
            q.View = view;
            q.Search = searchTxt.Text;
            string lf = listFilter.SelectedItem as string;
            if (lf == null || lf == "全部清单") q.List = null;
            else if (lf == "收件箱") q.List = "";
            else q.List = lf;
            string tf = tagFilter.SelectedItem as string;
            q.Tag = (tf == null || tf == "全部标签") ? null : tf;
            int si = sortCombo.SelectedIndex;
            q.Sort = si == 1 ? "due" : (si == 2 ? "priority" : (si == 3 ? "title" : "default"));
            q.Completed = filterCompleted;
            q.From = filterFrom;
            q.To = filterTo;

            visible = store.Query(q, DateTime.Now);
            int sel = -1;
            if (selItem != null)
            {
                for (int i = 0; i < visible.Count; i++)
                    if (object.ReferenceEquals(visible[i], selItem)) { sel = i; break; }
            }
            int oldSel = lst.SelectedIndex;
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
            int done = 0;
            foreach (TaskItem it in visible) if (it.Status == 2) done++;
            lblSummary.Text = visible.Count == 0 ? "暂无任务" : (visible.Count + " 项 · " + (visible.Count - done) + " 项未完成");
            Text = "快速记录 · 待办与提醒 (" + visible.Count + ")";
            if (visible.Count == 0)
            {
                lst.SelectedIndex = -1;
                lst.Invalidate();
                return;
            }
            if (sel < 0) sel = oldSel;
            if (sel < 0) sel = 0;
            if (sel >= visible.Count) sel = visible.Count - 1;
            lst.SelectedIndex = sel;
            lst.Invalidate();
        }

        void SelectItem(TaskItem it)
        {
            for (int i = 0; i < visible.Count; i++)
            {
                if (object.ReferenceEquals(visible[i], it)) { lst.SelectedIndex = i; return; }
            }
        }

        static string RepeatTokenFromDisplay(string s)
        {
            s = (s ?? "").Trim();
            if (s.Length == 0 || s == "不重复") return "";
            int sp = s.IndexOf(' ');
            if (sp > 0) s = s.Substring(0, sp);
            if (s.StartsWith("@")) return s;
            if (s == "每天") return "@daily";
            if (s == "每周") return "@weekly";
            if (s == "每月") return "@monthly";
            return "";
        }

        static List<string> ParseTags(string s)
        {
            List<string> res = new List<string>();
            if (string.IsNullOrEmpty(s)) return res;
            string[] parts = s.Split(new char[] { ' ', ',', '，', ';', '；', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string p in parts)
            {
                string t = p.Trim().TrimStart('#');
                if (t.Length > 0) res.Add(t);
            }
            return res;
        }

        static string SelectedValue(string[] labels, string[] values, ComboBox c)
        {
            int i = c.SelectedIndex;
            if (i < 0 || i >= values.Length) return values.Length > 0 ? values[0] : "";
            return values[i];
        }

        void AddFromInput()
        {
            string text = addTxt.Text.Trim();
            if (text.Length == 0) return;
            ParsedInput p = TimeParser.Parse(text, DateTime.Now);
            if (p.Content.Length == 0) return;
            string listName = advList.Text.Trim();
            if (listName == "收件箱") listName = "";
            string priority = SelectedValue(PriorityLabels, PriorityValues, advPriority);
            string repeat = RepeatTokenFromDisplay(advRepeat.Text);
            string icon = SelectedValue(IconLabels, IconValues, advIcon);
            TaskItem it = store.Add(p.Content, p.Due, listName, priority, repeat, icon, ParseTags(advTags.Text), advNote.Text.Trim());
            addTxt.Text = "";
            advTags.Text = "";
            advNote.Text = "";
            lastUndo = null;
            btnUndo.Enabled = false;
            host.SaveStore();
            RefreshList();
            SelectItem(it);
            if (p.Due.HasValue)
                SetStatus("已添加，提醒时间 " + p.Due.Value.ToString("yyyy-MM-dd HH:mm"), Ui.Accent);
        }

        void ToggleItem(TaskItem it)
        {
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
            lastUndo = null;
            btnUndo.Enabled = false;
            host.SaveStore();
            RefreshList();
            SelectItem(it);
        }

        void ToggleSelected()
        {
            ToggleItem(SelectedItem());
        }

        void Snooze(TimeSpan span)
        {
            TaskItem it = SelectedItem();
            if (it == null || it.Raw) return;
            DateTime baseTime = it.Due.HasValue ? it.Due.Value : DateTime.Now;
            DateTime t = TimeParser.RoundToMinute(baseTime.Add(span));
            it.Due = t;
            it.Status = 0;
            host.SaveStore();
            host.Balloon("已延后到 " + t.ToString("MM-dd HH:mm"), it.Content);
            RefreshList();
            SelectItem(it);
        }

        void EditSelected()
        {
            TaskItem it = SelectedItem();
            if (it == null || it.Raw) return;
            using (TaskEditDialog dlg = new TaskEditDialog(it, store))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                dlg.ApplyTo(it);
            }
            lastUndo = null;
            btnUndo.Enabled = false;
            host.SaveStore();
            RefreshList();
            SelectItem(it);
        }

        void IndentSelected()
        {
            TaskItem it = SelectedItem();
            if (it == null || it.Raw) return;
            int idx = visible.IndexOf(it);
            TaskItem parent = null;
            for (int i = idx - 1; i >= 0; i--)
            {
                if (visible[i].Raw) continue;
                if (store.VisibleDepth(visible[i], visible) < store.VisibleDepth(it, visible)) { parent = visible[i]; break; }
            }
            if (parent == null && idx > 0) parent = visible[idx - 1];
            if (parent == null || !store.SetParent(it, parent))
            {
                SetStatus("没有可用的父任务", Ui.Warning);
                return;
            }
            host.SaveStore();
            RefreshList();
            SelectItem(it);
        }

        void OutdentSelected()
        {
            TaskItem it = SelectedItem();
            if (it == null || it.Raw || it.Parent == null) return;
            it.Parent = it.Parent.Parent;
            host.SaveStore();
            RefreshList();
            SelectItem(it);
        }

        void DeleteSelected()
        {
            TaskItem it = SelectedItem();
            if (it == null) return;
            UndoEntry todo = store.Delete(it);
            lastUndo = todo;
            btnUndo.Enabled = true;
            host.SaveStore();
            RefreshList();
            SetStatus("已删除“" + it.Content + "” · Ctrl+Z 或点击撤销", Ui.Warning);
        }

        void UndoLast()
        {
            if (lastUndo == null) return;
            store.Restore(lastUndo);
            lastUndo = null;
            btnUndo.Enabled = false;
            host.SaveStore();
            RefreshList();
            SetStatus("已撤销", Ui.Accent);
        }

        public void ApplyManageFilters(DateTime? from, DateTime? to, bool? completed)
        {
            filterFrom = from;
            filterTo = to;
            filterCompleted = completed;
            RefreshList();
        }

        public void ClearCompletedWithUndo()
        {
            UndoEntry todo = store.DeleteCompleted();
            lastUndo = todo;
            btnUndo.Enabled = true;
            host.SaveStore();
            RefreshList();
            SetStatus("已清除已完成任务 · 可撤销", Ui.Warning);
        }

        void OpenManage()
        {
            string before = host.Config.Theme;
            using (ManageForm dlg = new ManageForm(host, store, this, filterFrom, filterTo, filterCompleted))
            {
                dlg.ShowDialog(this);
            }
            if (host.Config.Theme != before) host.ReloadAfterThemeChange();
        }

        void SetStatus(string text, Color color)
        {
            lblStatus.Text = text;
            lblStatus.ForeColor = color;
            statusTimer.Stop();
            statusTimer.Start();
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
            else if (e.KeyCode == Keys.F2)
            {
                e.SuppressKeyPress = true;
                EditSelected();
            }
            else if (e.Control && e.KeyCode == Keys.Z)
            {
                e.SuppressKeyPress = true;
                UndoLast();
            }
        }

        void Lst_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            dragStart = e.Location;
            int idx = lst.IndexFromPoint(e.Location);
            dragSrc = (idx >= 0 && idx < visible.Count) ? visible[idx] : null;
        }

        void Lst_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            int idx = lst.IndexFromPoint(e.Location);
            if (idx < 0 || idx >= visible.Count) return;
            TaskItem it = visible[idx];
            int depth = store.VisibleDepth(it, visible);
            int boxX = 28 + depth * 20;
            Rectangle box = new Rectangle(boxX, idx * lst.ItemHeight + 21, 18, 18);
            if (box.Contains(e.Location))
            {
                ToggleItem(it);
            }
        }

        void Lst_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && dragSrc != null)
            {
                Size sz = SystemInformation.DragSize;
                Rectangle r = new Rectangle(dragStart.X - sz.Width / 2, dragStart.Y - sz.Height / 2, sz.Width, sz.Height);
                if (!r.Contains(e.Location))
                {
                    TaskItem src = dragSrc;
                    dragSrc = null;
                    lst.DoDragDrop(src, DragDropEffects.Move);
                    return;
                }
            }
            int idx = lst.IndexFromPoint(e.Location);
            if (idx < 0 || idx >= visible.Count) idx = -1;
            if (idx != hoverIndex)
            {
                int old = hoverIndex;
                hoverIndex = idx;
                InvalidateRow(old);
                InvalidateRow(hoverIndex);
            }
        }

        void UpdateHoverFromPointer()
        {
            if (!lst.IsHandleCreated || !lst.Visible) return;
            int idx = lst.IndexFromPoint(lst.PointToClient(Cursor.Position));
            if (idx < 0 || idx >= visible.Count) idx = -1;
            if (idx != hoverIndex)
            {
                int old = hoverIndex;
                hoverIndex = idx;
                InvalidateRow(old);
                InvalidateRow(hoverIndex);
            }
        }

        void InvalidateRow(int index)
        {
            if (!lst.IsHandleCreated || index < 0 || index >= lst.Items.Count) return;
            Rectangle r = lst.GetItemRectangle(index);
            if (r.Width > 0 && r.Height > 0) lst.Invalidate(r);
        }

        void Lst_DragOver(object sender, DragEventArgs e)
        {
            Point p = lst.PointToClient(new Point(e.X, e.Y));
            int idx = lst.IndexFromPoint(p);
            int oldDrop = dropIndex;
            bool oldChild = dragAsChild;
            if (idx < 0 || idx >= visible.Count)
            {
                dropIndex = -1;
                dragAsChild = false;
            }
            else
            {
                dropIndex = idx;
                int depth = store.VisibleDepth(visible[idx], visible);
                int leftEdge = 22 + depth * 20;
                dragAsChild = p.X >= leftEdge && p.X < leftEdge + 120;
            }
            e.Effect = DragDropEffects.Move;
            if (oldDrop != dropIndex)
            {
                InvalidateRow(oldDrop);
                InvalidateRow(dropIndex);
            }
            else if (oldDrop >= 0 && oldChild != dragAsChild)
            {
                InvalidateRow(dropIndex);
            }
        }

        void Lst_DragDrop(object sender, DragEventArgs e)
        {
            TaskItem src = e.Data.GetData(typeof(TaskItem)) as TaskItem;
            int idx = dropIndex;
            bool asChild = dragAsChild;
            int oldDrop = dropIndex;
            dropIndex = -1;
            dragAsChild = false;
            if (src == null) { InvalidateRow(oldDrop); return; }
            if (idx < 0 || idx >= visible.Count)
            {
                store.SetParent(src, null);
            }
            else
            {
                TaskItem target = visible[idx];
                if (target == null || object.ReferenceEquals(target, src)) { InvalidateRow(oldDrop); return; }
                if (store.IsDescendantOrSelf(target, src)) { InvalidateRow(oldDrop); return; }
                if (asChild) store.SetParent(src, target);
                else store.SetParent(src, target.Parent);
            }
            lastUndo = null;
            btnUndo.Enabled = false;
            host.SaveStore();
            RefreshList();
            SelectItem(src);
            SetStatus("已调整层级", Ui.Accent);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                if (searchTxt.Focused && searchTxt.Text.Length > 0) { searchTxt.Text = ""; return; }
                Hide();
            }
            else if (e.Control && e.KeyCode == Keys.N)
            {
                addTxt.Focus();
                addTxt.SelectAll();
            }
            else if (e.Control && e.KeyCode == Keys.F)
            {
                searchTxt.Focus();
                searchTxt.SelectAll();
            }
            else if (e.Control && e.KeyCode == Keys.Z)
            {
                UndoLast();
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

        static void DrawTaskIcon(Graphics g, Rectangle r, string name, Color color)
        {
            if (string.IsNullOrEmpty(name)) return;
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen p = new Pen(color, 1.5F))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;
                int cx = r.X + r.Width / 2;
                int cy = r.Y + r.Height / 2;
                if (name == "star")
                {
                    PointF[] pts = new PointF[10];
                    for (int i = 0; i < 10; i++)
                    {
                        double ang = -Math.PI / 2 + i * Math.PI / 5;
                        float rad = (i % 2 == 0) ? 6F : 2.7F;
                        pts[i] = new PointF(cx + (float)(Math.Cos(ang) * rad), cy + (float)(Math.Sin(ang) * rad));
                    }
                    using (SolidBrush b = new SolidBrush(color)) g.FillPolygon(b, pts);
                }
                else if (name == "flag")
                {
                    g.DrawLine(p, cx - 4, cy - 6, cx - 4, cy + 6);
                    PointF[] tri = new PointF[] { new PointF(cx - 3, cy - 6), new PointF(cx + 6, cy - 3), new PointF(cx - 3, cy) };
                    using (SolidBrush b = new SolidBrush(color)) g.FillPolygon(b, tri);
                }
                else if (name == "calendar")
                {
                    g.DrawRectangle(p, cx - 6, cy - 5, 12, 11);
                    g.DrawLine(p, cx - 6, cy - 1, cx + 6, cy - 1);
                    g.DrawLine(p, cx - 3, cy - 7, cx - 3, cy - 4);
                    g.DrawLine(p, cx + 3, cy - 7, cx + 3, cy - 4);
                }
                else if (name == "clock")
                {
                    g.DrawEllipse(p, cx - 6, cy - 6, 12, 12);
                    g.DrawLine(p, cx, cy, cx, cy - 4);
                    g.DrawLine(p, cx, cy, cx + 3, cy + 1);
                }
                else if (name == "list")
                {
                    for (int i = -1; i <= 1; i++) g.DrawLine(p, cx - 6, cy + i * 4, cx + 6, cy + i * 4);
                }
                else if (name == "heart")
                {
                    using (GraphicsPath gp = new GraphicsPath())
                    {
                        gp.AddBezier(cx, cy + 5, cx - 8, cy - 2, cx - 4, cy - 7, cx, cy - 2);
                        gp.AddBezier(cx, cy + 5, cx + 8, cy - 2, cx + 4, cy - 7, cx, cy - 2);
                        using (SolidBrush b = new SolidBrush(color)) g.FillPath(b, gp);
                    }
                }
                else if (name == "book")
                {
                    g.DrawRectangle(p, cx - 6, cy - 6, 11, 12);
                    g.DrawLine(p, cx - 2, cy - 6, cx - 2, cy + 6);
                }
                else if (name == "cart")
                {
                    g.DrawLines(p, new PointF[] { new PointF(cx - 7, cy - 5), new PointF(cx - 4, cy - 5), new PointF(cx - 2, cy + 3), new PointF(cx + 5, cy + 3), new PointF(cx + 7, cy - 2), new PointF(cx - 3, cy - 2) });
                    g.DrawEllipse(p, cx - 1, cy + 4, 2.5F, 2.5F);
                    g.DrawEllipse(p, cx + 4, cy + 4, 2.5F, 2.5F);
                }
                else if (name == "home")
                {
                    g.DrawLines(p, new PointF[] { new PointF(cx - 6, cy), new PointF(cx, cy - 6), new PointF(cx + 6, cy) });
                    g.DrawRectangle(p, cx - 4, cy, 8, 5);
                }
                else if (name == "work")
                {
                    g.DrawRectangle(p, cx - 7, cy - 3, 14, 9);
                    g.DrawRectangle(p, cx - 3, cy - 6, 6, 3);
                }
                else if (name == "mail")
                {
                    g.DrawRectangle(p, cx - 7, cy - 4, 14, 9);
                    g.DrawLines(p, new PointF[] { new PointF(cx - 7, cy - 4), new PointF(cx, cy + 1), new PointF(cx + 7, cy - 4) });
                }
                else if (name == "phone")
                {
                    g.DrawRectangle(p, cx - 3, cy - 6, 6, 12);
                    g.DrawLine(p, cx - 1, cy + 4, cx + 1, cy + 4);
                }
                else if (name == "bulb")
                {
                    g.DrawEllipse(p, cx - 4, cy - 6, 8, 8);
                    g.DrawLine(p, cx - 2, cy + 3, cx + 2, cy + 3);
                    g.DrawLine(p, cx - 1, cy + 5, cx + 1, cy + 5);
                }
                else if (name == "pill")
                {
                    g.DrawLine(p, cx - 5, cy + 5, cx + 5, cy - 5);
                    g.DrawEllipse(p, cx - 6, cy - 1, 4, 4);
                    g.DrawEllipse(p, cx + 2, cy - 6, 4, 4);
                }
                else if (name == "note")
                {
                    g.DrawRectangle(p, cx - 5, cy - 6, 10, 12);
                    g.DrawLine(p, cx - 2, cy - 2, cx + 2, cy - 2);
                    g.DrawLine(p, cx - 2, cy + 1, cx + 2, cy + 1);
                }
                else
                {
                    using (SolidBrush b = new SolidBrush(color)) g.FillEllipse(b, cx - 4, cy - 4, 8, 8);
                }
            }
            g.SmoothingMode = old;
        }

        void Lst_PaintEmpty(object sender, PaintEventArgs e)
        {
            if (visible.Count > 0) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int cx = lst.ClientSize.Width / 2;
            int cy = Math.Max(80, lst.ClientSize.Height / 2 - 70);
            Rectangle art = new Rectangle(cx - 30, cy, 60, 60);
            Ui.FillRound(g, art, 16, Ui.AccentSoft);
            using (Pen p = new Pen(Ui.Accent, 2.2F))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;
                g.DrawLine(p, cx - 10, cy + 30, cx + 10, cy + 30);
                g.DrawLine(p, cx - 6, cy + 22, cx + 6, cy + 22);
                g.DrawLine(p, cx - 2, cy + 14, cx + 2, cy + 14);
            }
            bool filtered = view != TaskView.All || !string.IsNullOrEmpty(searchTxt.Text) ||
                (listFilter.SelectedIndex > 0) || (tagFilter.SelectedIndex > 0) || filterFrom.HasValue || filterTo.HasValue || filterCompleted.HasValue;
            string title = filtered ? "当前筛选下没有任务" : "还没有任务";
            string sub = filtered ? "试试调整搜索关键词或清除筛选条件" : "在下方输入框记录第一条，支持中文时间识别";
            string hint = "Ctrl+N 新建任务 · Ctrl+F 搜索";
            Rectangle r1 = new Rectangle(0, cy + 76, lst.ClientSize.Width, 28);
            Rectangle r2 = new Rectangle(0, cy + 104, lst.ClientSize.Width, 24);
            Rectangle r3 = new Rectangle(0, cy + 132, lst.ClientSize.Width, 22);
            using (Font f1 = Ui.Font(12F, FontStyle.Bold))
            using (Font f2 = Ui.Font(9F))
            using (Font f3 = Ui.Font(8.5F))
            {
                TextRenderer.DrawText(g, title, f1, r1, Ui.TextMain,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, sub, f2, r2, Ui.TextSub,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, hint, f3, r3, Ui.TextFaint,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }

        void Lst_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= visible.Count) return;
            TaskItem it = visible[e.Index];
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            bool done = it.Status == 2;
            DateTime now = DateTime.Now;
            int depth = store.VisibleDepth(it, visible);
            int ind = depth * 20;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle row = e.Bounds;
            Rectangle card = new Rectangle(row.X + 10, row.Y + 4, row.Width - 20, row.Height - 8);
            Color cardBg = Ui.Surface;
            Color cardBorder = Ui.Border;
            if (selected)
            {
                cardBg = Ui.AccentSoft;
                cardBorder = Ui.Accent;
            }
            else if (e.Index == hoverIndex)
            {
                cardBg = Ui.HoverBg;
                cardBorder = Ui.BorderStrong;
            }
            else if (done)
            {
                cardBg = Ui.IsDark ? Ui.Surface : Ui.SurfaceAlt;
            }
            if (e.Index == dropIndex)
            {
                cardBg = Ui.AccentSoft;
                cardBorder = Ui.Accent;
            }
            Ui.DrawCard(g, card, cardBg, cardBorder, Ui.CardRadius);

            int boxX = card.Left + 16 + ind;
            int boxY = card.Top + (card.Height - 18) / 2;
            Rectangle box = new Rectangle(boxX, boxY, 18, 18);
            Color boxBg = done ? Ui.Accent : Ui.InputBg;
            Color boxBorder = done ? Ui.Accent : (it.Status == 1 ? Ui.Warning : Ui.BorderStrong);
            Ui.FillRound(g, box, 5, boxBg);
            using (Pen p = new Pen(boxBorder, 1.4F))
            using (GraphicsPath gp = Ui.RoundRect(box, 5))
                g.DrawPath(p, gp);
            if (done)
            {
                using (Pen p = new Pen(Ui.OnAccent, 2F))
                {
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    p.LineJoin = LineJoin.Round;
                    g.DrawLines(p, new PointF[]
                    {
                        new PointF(boxX + 4.5F, boxY + 9F),
                        new PointF(boxX + 8F, boxY + 12.5F),
                        new PointF(boxX + 13.5F, boxY + 6F)
                    });
                }
            }
            else if (it.Status == 1)
            {
                using (SolidBrush b = new SolidBrush(Ui.Warning))
                    g.FillEllipse(b, boxX + 6, boxY + 6, 6, 6);
            }

            int x = box.Right + 10;
            string timeText;
            Color timeColor;
            if (it.Due.HasValue)
            {
                timeText = it.Due.Value.Year == now.Year
                    ? it.Due.Value.ToString("MM-dd HH:mm")
                    : it.Due.Value.ToString("yyyy-MM-dd HH:mm");
                if (done) timeColor = Ui.TextFaint;
                else if (it.Status == 0 && it.Due.Value <= now) timeColor = Ui.Danger;
                else timeColor = Ui.TextSub;
            }
            else
            {
                timeText = "--";
                timeColor = Ui.TextFaint;
            }
            Rectangle tr = new Rectangle(x, card.Top, 92, card.Height);
            TextRenderer.DrawText(g, timeText, timeFont, tr, timeColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            x = tr.Right + 2;

            string badge = null;
            Color badgeBg = Ui.NeutralSoft, badgeFg = Ui.TextSub;
            if (it.Status == 1)
            {
                badge = "已提醒"; badgeBg = Ui.WarningSoft; badgeFg = Ui.Warning;
            }
            else if (!it.Due.HasValue)
            {
                badge = "随记"; badgeBg = Ui.NeutralSoft; badgeFg = Ui.TextSub;
            }
            else if (!done && it.Due.Value <= now)
            {
                badge = "已逾期"; badgeBg = Ui.DangerSoft; badgeFg = Ui.Danger;
            }
            if (badge != null)
            {
                Rectangle br = new Rectangle(x, card.Top + (card.Height - 20) / 2, 46, 20);
                Ui.DrawPill(g, br, badgeBg, badgeFg, badge, badgeFont);
                x = br.Right + 8;
            }
            else
            {
                x += 4;
            }

            if (it.Icon.Length > 0)
            {
                Rectangle ir = new Rectangle(x, card.Top + (card.Height - 16) / 2, 16, 16);
                DrawTaskIcon(g, ir, it.Icon, done ? Ui.TextFaint : Ui.Accent);
                x += 22;
            }
            if (!done && it.Priority != "normal")
            {
                Color pc = it.Priority == "high" ? Ui.Danger : Ui.TextFaint;
                using (SolidBrush b = new SolidBrush(pc))
                    g.FillEllipse(b, x, card.Top + card.Height / 2 - 3, 6, 6);
                x += 12;
            }

            int rightLimit = card.Right - 14;
            Rectangle cr = new Rectangle(x, card.Top, Math.Max(40, rightLimit - x), card.Height);
            string meta = "";
            if (it.Tags.Count > 0)
            {
                for (int i = 0; i < it.Tags.Count; i++) meta += (meta.Length > 0 ? "  " : "") + "#" + it.Tags[i];
            }
            if (it.ListName.Length > 0) meta += (meta.Length > 0 ? "  " : "") + "[" + it.ListName + "]";
            if (!string.IsNullOrEmpty(it.Note)) meta += (meta.Length > 0 ? "  " : "") + "备注";
            if (it.RepeatToken.Length > 0) meta += (meta.Length > 0 ? "  " : "") + it.RepeatToken;

            Font cf = done ? strikeFont : titleFont;
            Color cc = done ? Ui.TextFaint : Ui.TextMain;
            int titleW = 0;
            if (meta.Length == 0)
            {
                TextRenderer.DrawText(g, it.Content, cf, cr, cc,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
            else
            {
                Size ts = TextRenderer.MeasureText(g, it.Content, cf, new Size(4000, card.Height), TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                titleW = Math.Min(cr.Width - 40, ts.Width);
                Rectangle tRect = new Rectangle(cr.Left, cr.Top, Math.Max(20, titleW), cr.Height);
                TextRenderer.DrawText(g, it.Content, cf, tRect, cc,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                int mx = cr.Left + Math.Min(titleW + 10, cr.Width - 30);
                Rectangle mRect = new Rectangle(mx, cr.Top + 2, Math.Max(10, cr.Right - mx), cr.Height);
                TextRenderer.DrawText(g, meta, metaFont, mRect, done ? Ui.TextFaint : Ui.Accent,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }

            if (e.Index == dropIndex)
            {
                if (dragAsChild)
                {
                    Rectangle zone = new Rectangle(card.Left + ind + 10, card.Top + 6, 86, card.Height - 12);
                    Ui.FillRound(g, zone, 6, Ui.Accent);
                    TextRenderer.DrawText(g, "设为子任务", badgeFont, zone, Ui.OnAccent,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                }
                else
                {
                    using (Pen p = new Pen(Ui.Accent, 2.2F))
                    {
                        p.StartCap = LineCap.Round;
                        p.EndCap = LineCap.Round;
                        g.DrawLine(p, card.Left + 12, card.Bottom - 2, card.Right - 12, card.Bottom - 2);
                    }
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (badgeFont != null) badgeFont.Dispose();
                if (timeFont != null) timeFont.Dispose();
                if (titleFont != null) titleFont.Dispose();
                if (strikeFont != null) strikeFont.Dispose();
                if (metaFont != null) metaFont.Dispose();
                if (summaryFont != null) summaryFont.Dispose();
                if (titleBigFont != null) titleBigFont.Dispose();
                if (statusTimer != null) statusTimer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
