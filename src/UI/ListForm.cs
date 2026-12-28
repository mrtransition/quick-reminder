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
        Panel topPanel, bottom, advPanel;
        TextBox addTxt, searchTxt, advTags, advNote;
        ComboBox listFilter, tagFilter, sortCombo;
        ComboBox advList, advPriority, advRepeat, advIcon;
        Button addBtn, btnToggle, btnSnooze1, btnSnooze2, btnEdit, btnDel, btnUndo;
        Button btnIndent, btnOutdent, btnMore, btnOpen, btnClose, btnManage;
        Button btnViewAll, btnViewToday, btnViewSoon, btnViewOverdue;
        Label lblStatus, lblList, lblPriority, lblRepeat, lblIcon, lblTags, lblNote;
        Font badgeFont, timeFont, strikeFont;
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

        static readonly string[] PriorityLabels = new string[] { "普通", "高", "低" };
        static readonly string[] PriorityValues = new string[] { "normal", "high", "low" };
        static readonly string[] IconLabels = new string[] { "无图标", "星标", "旗标", "日历", "时钟", "清单", "爱心", "书本", "购物", "家", "工作", "邮件", "电话", "灵感", "吃药", "备注" };
        static readonly string[] IconValues = new string[] { "", "star", "flag", "calendar", "clock", "list", "heart", "book", "cart", "home", "work", "mail", "phone", "bulb", "pill", "note" };
        const string DefaultHint = "双击完成 · F2 编辑 · 拖到行首设为子任务，拖到空白处设为主任务";

        public ListForm(TrayHost host, TaskStore store)
        {
            this.host = host;
            this.store = store;
            Ui.EnsureInit(host.Config);
            Text = "快速记录 · 待办与提醒";
            ClientSize = new Size(860, 600);
            MinimumSize = new Size(760, 500);
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = true;
            BackColor = Ui.Bg;
            ForeColor = Ui.TextMain;
            Font = new Font(Ui.FontName, 10F);
            KeyPreview = true;
            try { Icon = Program.AppIcon; } catch { }

            badgeFont = new Font(Ui.FontName, 8F);
            timeFont = new Font(Ui.FontName, 9.5F);
            strikeFont = new Font(Ui.FontName, 10.5F, FontStyle.Strikeout);

            lst = new ListBox();
            lst.Dock = DockStyle.Fill;
            lst.DrawMode = DrawMode.OwnerDrawFixed;
            lst.ItemHeight = 42;
            lst.BorderStyle = BorderStyle.None;
            lst.IntegralHeight = false;
            lst.SelectionMode = SelectionMode.One;
            lst.Font = new Font(Ui.FontName, 10.5F);
            lst.BackColor = Ui.Bg;
            lst.ForeColor = Ui.TextMain;
            lst.HorizontalScrollbar = false;
            lst.AllowDrop = true;
            lst.DrawItem += Lst_DrawItem;
            lst.DoubleClick += delegate { ToggleSelected(); };
            lst.KeyDown += Lst_KeyDown;
            lst.MouseDown += Lst_MouseDown;
            lst.MouseMove += Lst_MouseMove;
            lst.DragEnter += delegate(object s, DragEventArgs e) { e.Effect = DragDropEffects.Move; };
            lst.DragOver += Lst_DragOver;
            lst.DragLeave += delegate(object s, EventArgs e) { dropIndex = -1; dragSrc = null; lst.Invalidate(); };
            lst.DragDrop += Lst_DragDrop;
            lst.Paint += delegate(object s, PaintEventArgs e)
            {
                if (visible.Count == 0)
                {
                    string empty = view == TaskView.All && string.IsNullOrEmpty(searchTxt.Text) ? "暂无记录 · 在下方输入框记录第一条" : "当前筛选下暂无记录";
                    Rectangle r = new Rectangle(0, 28, lst.ClientSize.Width, 30);
                    TextRenderer.DrawText(e.Graphics, empty, lst.Font, r, Ui.TextFaint,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
            };

            topPanel = new Panel();
            topPanel.Dock = DockStyle.Top;
            topPanel.Height = 86;
            topPanel.BackColor = Ui.Panel;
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

            btnManage = Ui.FlatButton("管理");
            btnManage.Size = new Size(64, 26);
            btnManage.Font = new Font(Ui.FontName, 9F);
            btnManage.Click += delegate { OpenManage(); };
            topPanel.Controls.Add(btnManage);

            searchTxt = new TextBox();
            searchTxt.BorderStyle = BorderStyle.FixedSingle;
            searchTxt.Font = new Font(Ui.FontName, 9.5F);
            Ui.StyleInput(searchTxt);
            searchTxt.Location = new Point(12, 48);
            searchTxt.Width = 170;
            searchTxt.TextChanged += delegate { RefreshList(); };
            topPanel.Controls.Add(searchTxt);

            listFilter = MakeCombo(190, 72);
            listFilter.SelectedIndexChanged += delegate { if (!rebuildingFilters) RefreshList(); };
            topPanel.Controls.Add(listFilter);

            tagFilter = MakeCombo(270, 96);
            tagFilter.SelectedIndexChanged += delegate { if (!rebuildingFilters) RefreshList(); };
            topPanel.Controls.Add(tagFilter);

            sortCombo = MakeCombo(374, 96);
            sortCombo.Items.AddRange(new object[] { "默认排序", "按提醒时间", "按优先级", "按标题" });
            sortCombo.SelectedIndex = 0;
            sortCombo.SelectedIndexChanged += delegate { if (!rebuildingFilters) RefreshList(); };
            topPanel.Controls.Add(sortCombo);

            Label filterHint = new Label();
            filterHint.AutoSize = false;
            filterHint.Location = new Point(484, 49);
            filterHint.Size = new Size(360, 22);
            filterHint.TextAlign = ContentAlignment.MiddleRight;
            filterHint.ForeColor = Ui.TextFaint;
            filterHint.BackColor = Ui.Panel;
            filterHint.Font = new Font(Ui.FontName, 8.5F);
            filterHint.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            filterHint.Text = "搜索标题 / 标签 / 备注 / 清单";
            topPanel.Controls.Add(filterHint);
            topPanel.Resize += delegate
            {
                btnManage.Left = topPanel.ClientSize.Width - 14 - btnManage.Width;
                btnManage.Top = 8;
                filterHint.Left = btnManage.Left - 12 - filterHint.Width;
            };

            bottom = new Panel();
            bottom.Dock = DockStyle.Bottom;
            bottom.BackColor = Ui.Panel;
            bottom.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Ui.Line))
                    e.Graphics.DrawLine(p, 0, 0, bottom.Width, 0);
            };

            addTxt = new TextBox();
            addTxt.BorderStyle = BorderStyle.FixedSingle;
            addTxt.Font = new Font(Ui.FontName, 10.5F);
            Ui.StyleInput(addTxt);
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

            btnMore = Ui.FlatButton("更多选项");
            btnMore.Size = new Size(88, 30);
            btnMore.Click += delegate
            {
                showAdvanced = !showAdvanced;
                btnMore.Text = showAdvanced ? "收起选项" : "更多选项";
                advPanel.Visible = showAdvanced;
                LayoutBottom();
            };

            advPanel = new Panel();
            advPanel.BackColor = Ui.Panel;
            advPanel.Visible = false;

            advList = MakeCombo(0, 92);
            advList.DropDownStyle = ComboBoxStyle.DropDown;
            advList.Items.Add("收件箱");
            advList.Text = "收件箱";
            advPanel.Controls.Add(advList);

            advPriority = MakeCombo(0, 66);
            advPriority.DropDownStyle = ComboBoxStyle.DropDownList;
            advPriority.Items.AddRange(PriorityLabels);
            advPriority.SelectedIndex = 0;
            advPanel.Controls.Add(advPriority);

            advRepeat = MakeCombo(0, 118);
            advRepeat.DropDownStyle = ComboBoxStyle.DropDown;
            advRepeat.Items.AddRange(new object[] { "不重复", "@daily 每天", "@weekly 每周", "@monthly 每月" });
            advRepeat.Text = "不重复";
            advPanel.Controls.Add(advRepeat);

            advIcon = MakeCombo(0, 86);
            advIcon.DropDownStyle = ComboBoxStyle.DropDownList;
            advIcon.Items.AddRange(IconLabels);
            advIcon.SelectedIndex = 0;
            advPanel.Controls.Add(advIcon);

            advTags = new TextBox();
            advTags.BorderStyle = BorderStyle.FixedSingle;
            advTags.Font = new Font(Ui.FontName, 9.5F);
            Ui.StyleInput(advTags);
            advTags.Width = 96;
            advTags.Height = 26;
            advPanel.Controls.Add(advTags);

            advNote = new TextBox();
            advNote.BorderStyle = BorderStyle.FixedSingle;
            advNote.Font = new Font(Ui.FontName, 9.5F);
            Ui.StyleInput(advNote);
            advNote.Height = 26;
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
            btnToggle.Size = new Size(96, 30);
            btnToggle.Click += delegate { ToggleSelected(); };

            btnSnooze1 = Ui.FlatButton("延后 " + host.Config.SnoozeMinutes + " 分");
            btnSnooze1.Size = new Size(88, 30);
            btnSnooze1.Click += delegate { Snooze(TimeSpan.FromMinutes(host.Config.SnoozeMinutes)); };

            btnSnooze2 = Ui.FlatButton("延后 1 时");
            btnSnooze2.Size = new Size(84, 30);
            btnSnooze2.Click += delegate { Snooze(TimeSpan.FromHours(1)); };

            btnEdit = Ui.FlatButton("编辑");
            btnEdit.Size = new Size(54, 30);
            btnEdit.Click += delegate { EditSelected(); };

            btnIndent = Ui.FlatButton("子任务");
            btnIndent.Size = new Size(64, 30);
            btnIndent.Click += delegate { IndentSelected(); };

            btnOutdent = Ui.FlatButton("取消子任务");
            btnOutdent.Size = new Size(78, 30);
            btnOutdent.Click += delegate { OutdentSelected(); };

            btnDel = Ui.FlatButton("删除");
            btnDel.Size = new Size(54, 30);
            btnDel.Click += delegate { DeleteSelected(); };

            btnUndo = Ui.FlatButton("撤销");
            btnUndo.Size = new Size(54, 30);
            btnUndo.Enabled = false;
            btnUndo.Click += delegate { UndoLast(); };

            btnOpen = Ui.FlatButton("打开文件");
            btnOpen.Size = new Size(84, 30);
            btnOpen.Click += delegate { host.OpenDataFile(); };

            btnClose = Ui.FlatButton("关闭");
            btnClose.Size = new Size(64, 30);
            btnClose.Click += delegate { Hide(); };

            lblStatus = new Label();
            lblStatus.AutoSize = false;
            lblStatus.AutoEllipsis = true;
            lblStatus.ForeColor = Ui.TextSub;
            lblStatus.BackColor = Ui.Panel;
            lblStatus.Font = new Font(Ui.FontName, 8.5F);
            lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            lblStatus.Text = DefaultHint;
            bottom.Controls.Add(lblStatus);

            bottom.Controls.Add(addTxt);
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
            statusTimer.Tick += delegate { statusTimer.Stop(); lblStatus.Text = DefaultHint; lblStatus.ForeColor = Ui.TextSub; };

            Controls.Add(lst);
            Controls.Add(bottom);
            Controls.Add(topPanel);
            LayoutBottom();
            UpdateViewButtons();
            RebuildFilterControls();
        }

        Label MakeFieldLabel(string text)
        {
            Label l = new Label();
            l.AutoSize = true;
            l.Text = text;
            l.ForeColor = Ui.TextSub;
            l.BackColor = Ui.Panel;
            l.Font = new Font(Ui.FontName, 8.5F);
            return l;
        }

        ComboBox MakeCombo(int x, int width)
        {
            ComboBox c = new ComboBox();
            c.DropDownStyle = ComboBoxStyle.DropDownList;
            c.FlatStyle = FlatStyle.Flat;
            c.Font = new Font(Ui.FontName, 9F);
            c.Location = new Point(x, 47);
            c.Width = width;
            c.BackColor = Ui.InputBg;
            c.ForeColor = Ui.TextMain;
            return c;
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
                all[i].BackColor = active ? Ui.Accent : Ui.Bg;
                all[i].ForeColor = active ? Color.White : Ui.TextMain;
                all[i].FlatAppearance.MouseOverBackColor = active ? Ui.AccentDark : Ui.HoverBg;
                all[i].FlatAppearance.MouseDownBackColor = active ? Ui.AccentPressed : Ui.PressedBg;
                all[i].Invalidate();
            }
        }

        void LayoutBottom()
        {
            int w = bottom.ClientSize.Width;
            int addBtnW = 76;
            int moreW = 88;
            btnMore.Location = new Point(w - 14 - moreW, 12);
            addBtn.Location = new Point(btnMore.Left - 8 - addBtnW, 12);
            addTxt.Width = addBtn.Left - 10 - 14;
            addTxt.Location = new Point(14, 13);

            int advTop = 48;
            if (showAdvanced)
            {
                advPanel.Location = new Point(14, advTop);
                advPanel.Size = new Size(w - 28, 34);
                int x = 0;
                x = PlaceField(lblList, advList, x, 96, "清单");
                x = PlaceField(lblPriority, advPriority, x, 70, "优先级");
                x = PlaceField(lblRepeat, advRepeat, x, 122, "重复");
                x = PlaceField(lblIcon, advIcon, x, 90, "图标");
                x = PlaceField(lblTags, advTags, x, 100, "标签");
                lblNote.Location = new Point(x + 8, 9);
                advNote.Location = new Point(x + 8 + lblNote.Width + 6, 6);
                advNote.Width = Math.Max(80, advPanel.Width - advNote.Left - 4);
            }

            int y = showAdvanced ? 94 : 56;
            btnToggle.Location = new Point(14, y);
            btnSnooze1.Location = new Point(btnToggle.Right + 6, y);
            btnSnooze2.Location = new Point(btnSnooze1.Right + 6, y);
            btnEdit.Location = new Point(btnSnooze2.Right + 6, y);
            btnIndent.Location = new Point(btnEdit.Right + 6, y);
            btnOutdent.Location = new Point(btnIndent.Right + 6, y);
            btnDel.Location = new Point(btnOutdent.Right + 6, y);
            btnUndo.Location = new Point(btnDel.Right + 6, y);

            btnClose.Location = new Point(w - 14 - btnClose.Width, y);
            btnOpen.Location = new Point(btnClose.Left - 6 - btnOpen.Width, y);

            int statusY = y + 36;
            lblStatus.Location = new Point(14, statusY);
            lblStatus.Width = w - 28;
            bottom.Height = statusY + 26;
            topPanel.Height = 86;
        }

        int PlaceField(Label label, Control field, int x, int width, string caption)
        {
            label.Location = new Point(x, 9);
            int lx = x + label.Width + 6;
            field.Location = new Point(lx, 5);
            field.Width = width;
            if (field is TextBox) field.Top = 7;
            return lx + width + 8;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Ui.SetCue(addTxt, "快速添加：明天 9:00 交报告  或  买牛奶 #生活 !high +购物");
            Ui.SetCue(searchTxt, "搜索");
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
            Text = "快速记录 · 待办与提醒 (" + visible.Count + ")";
            if (visible.Count == 0)
            {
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

        static string RepeatDisplayFromToken(string token)
        {
            token = (token ?? "").Trim().ToLowerInvariant();
            if (token.Length == 0) return "不重复";
            if (token == "@daily") return "@daily 每天";
            if (token == "@weekly" || token.StartsWith("@weekly:")) return token;
            if (token == "@monthly" || token.StartsWith("@monthly:")) return token;
            return token;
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
            lastUndo = null;
            btnUndo.Enabled = false;
            host.SaveStore();
            RefreshList();
            SelectItem(it);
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
                SetStatus("没有可用的父任务", Color.FromArgb(180, 83, 9));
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
            SetStatus("已删除“" + it.Content + "” · Ctrl+Z 或点击撤销", Color.FromArgb(180, 83, 9));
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
            SetStatus("已清除已完成任务 · 可撤销", Color.FromArgb(180, 83, 9));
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

        void Lst_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || dragSrc == null) return;
            Size sz = SystemInformation.DragSize;
            Rectangle r = new Rectangle(dragStart.X - sz.Width / 2, dragStart.Y - sz.Height / 2, sz.Width, sz.Height);
            if (r.Contains(e.Location)) return;
            TaskItem src = dragSrc;
            dragSrc = null;
            lst.DoDragDrop(src, DragDropEffects.Move);
        }

        void Lst_DragOver(object sender, DragEventArgs e)
        {
            Point p = lst.PointToClient(new Point(e.X, e.Y));
            int idx = lst.IndexFromPoint(p);
            if (idx < 0 || idx >= visible.Count)
            {
                dropIndex = -1;
                dragAsChild = false;
            }
            else
            {
                dropIndex = idx;
                int depth = store.VisibleDepth(visible[idx], visible);
                int leftEdge = 10 + depth * 18;
                dragAsChild = p.X >= leftEdge && p.X < leftEdge + 80;
            }
            e.Effect = DragDropEffects.Move;
            lst.Invalidate();
        }

        void Lst_DragDrop(object sender, DragEventArgs e)
        {
            TaskItem src = e.Data.GetData(typeof(TaskItem)) as TaskItem;
            int idx = dropIndex;
            bool asChild = dragAsChild;
            dropIndex = -1;
            dragAsChild = false;
            if (src == null) { lst.Invalidate(); return; }
            if (idx < 0 || idx >= visible.Count)
            {
                store.SetParent(src, null);
            }
            else
            {
                TaskItem target = visible[idx];
                if (target == null || object.ReferenceEquals(target, src)) { lst.Invalidate(); return; }
                if (store.IsDescendantOrSelf(target, src)) { lst.Invalidate(); return; }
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

        static void FillRound(Graphics g, Rectangle r, int radius, Color c)
        {
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath gp = Ui.RoundRect(r, radius))
            using (SolidBrush b = new SolidBrush(c))
                g.FillPath(b, gp);
            g.SmoothingMode = old;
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
                    for (int i = -1; i <= 1; i++)
                    {
                        g.DrawLine(p, cx - 6, cy + i * 4, cx + 6, cy + i * 4);
                    }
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

        void Lst_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= visible.Count) return;
            TaskItem it = visible[e.Index];
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            bool done = it.Status == 2;
            DateTime now = DateTime.Now;
            int depth = store.VisibleDepth(it, visible);
            int ind = 10 + depth * 18;

            Color bg = selected ? Ui.SelectedBg : Ui.Bg;
            if (e.Index == dropIndex)
                bg = Ui.IsDark ? Color.FromArgb(49, 46, 129) : Color.FromArgb(224, 231, 255);
            using (SolidBrush b = new SolidBrush(bg))
                e.Graphics.FillRectangle(b, e.Bounds);

            if (depth > 0)
            {
                using (Pen p = new Pen(Ui.Line))
                {
                    e.Graphics.DrawLine(p, ind - 9, e.Bounds.Top, ind - 9, e.Bounds.Bottom - 6);
                    e.Graphics.DrawLine(p, ind - 9, e.Bounds.Top + e.Bounds.Height / 2, ind - 4, e.Bounds.Top + e.Bounds.Height / 2);
                }
            }

            string badge;
            Color badgeBg, badgeFg;
            if (done)
            {
                badge = "已完成";
                badgeBg = Ui.IsDark ? Color.FromArgb(51, 65, 85) : Color.FromArgb(241, 245, 249);
                badgeFg = Color.FromArgb(148, 163, 184);
            }
            else if (it.Status == 1)
            {
                badge = "已提醒";
                badgeBg = Ui.IsDark ? Color.FromArgb(120, 53, 15) : Color.FromArgb(254, 243, 199);
                badgeFg = Ui.IsDark ? Color.FromArgb(253, 230, 138) : Color.FromArgb(180, 83, 9);
            }
            else if (!it.Due.HasValue)
            {
                badge = "随记";
                badgeBg = Ui.IsDark ? Color.FromArgb(51, 65, 85) : Color.FromArgb(241, 245, 249);
                badgeFg = Ui.IsDark ? Color.FromArgb(203, 213, 225) : Color.FromArgb(71, 85, 105);
            }
            else if (it.Due.Value <= now)
            {
                badge = "已逾期";
                badgeBg = Ui.IsDark ? Color.FromArgb(127, 29, 29) : Color.FromArgb(254, 226, 226);
                badgeFg = Ui.IsDark ? Color.FromArgb(254, 202, 202) : Color.FromArgb(185, 28, 28);
            }
            else
            {
                badge = "待提醒";
                badgeBg = Ui.IsDark ? Color.FromArgb(49, 46, 129) : Color.FromArgb(224, 231, 255);
                badgeFg = Ui.IsDark ? Color.FromArgb(199, 210, 254) : Color.FromArgb(67, 56, 202);
            }

            Rectangle br = new Rectangle(ind, e.Bounds.Y + (e.Bounds.Height - 20) / 2, 56, 20);
            FillRound(e.Graphics, br, 6, badgeBg);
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
                else if (it.Status == 0 && it.Due.Value <= now) timeColor = Color.FromArgb(220, 38, 38);
                else timeColor = Ui.TextSub;
            }
            else
            {
                timeText = "--";
                timeColor = Ui.TextFaint;
            }
            Rectangle tr = new Rectangle(br.Right + 8, e.Bounds.Y, 110, e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, timeText, timeFont, tr, timeColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            int x = tr.Right + 4;
            if (it.Icon.Length > 0)
            {
                Rectangle ir = new Rectangle(x, e.Bounds.Y + (e.Bounds.Height - 16) / 2, 16, 16);
                DrawTaskIcon(e.Graphics, ir, it.Icon, done ? Ui.TextFaint : Ui.Accent);
                x += 20;
            }

            if (!done && it.Priority != "normal")
            {
                Color pc = it.Priority == "high" ? Color.FromArgb(220, 38, 38) : Color.FromArgb(148, 163, 184);
                using (SolidBrush b = new SolidBrush(pc))
                    e.Graphics.FillEllipse(b, x, e.Bounds.Y + e.Bounds.Height / 2 - 3, 6, 6);
                x += 12;
            }

            string text = it.Content;
            if (it.Tags.Count > 0)
            {
                for (int i = 0; i < it.Tags.Count; i++) text += "  #" + it.Tags[i];
            }
            if (it.ListName.Length > 0) text += "  [" + it.ListName + "]";
            if (!string.IsNullOrEmpty(it.Note)) text += "  · 备注";
            if (it.RepeatToken.Length > 0) text += "  " + it.RepeatToken;

            Rectangle cr = new Rectangle(x, e.Bounds.Y, e.Bounds.Width - x - 10, e.Bounds.Height);
            Font cf = done ? strikeFont : lst.Font;
            Color cc = done ? Ui.TextFaint : Ui.TextMain;
            TextRenderer.DrawText(e.Graphics, text, cf, cr, cc,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            if (e.Index == dropIndex)
            {
                using (Pen p = new Pen(Ui.Accent, 2F))
                {
                    if (dragAsChild)
                        e.Graphics.DrawRectangle(p, br.Left - 2, e.Bounds.Top + 1, 74, e.Bounds.Height - 3);
                    else
                        e.Graphics.DrawLine(p, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
                }
                if (dragAsChild)
                {
                    string tip = "设为子任务";
                    Rectangle tipR = new Rectangle(br.Left + 2, e.Bounds.Y + 2, 68, 14);
                    using (SolidBrush b = new SolidBrush(Ui.Accent))
                        e.Graphics.FillRectangle(b, tipR);
                    TextRenderer.DrawText(e.Graphics, tip, badgeFont, tipR, Color.White,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (badgeFont != null) badgeFont.Dispose();
                if (timeFont != null) timeFont.Dispose();
                if (strikeFont != null) strikeFont.Dispose();
                if (statusTimer != null) statusTimer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
