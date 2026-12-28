using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using QuickReminder.Core;

namespace QuickReminder.UI
{
    public class ManageForm : Form
    {
        readonly TrayHost host;
        readonly TaskStore store;
        readonly ListForm owner;
        CheckBox chkRange, chkFrom, chkTo, chkDark;
        UiDatePicker dtpFrom, dtpTo;
        UiComboBox cbStatus;
        ListBox lstLists;
        Label lblPreview;

        public ManageForm(TrayHost host, TaskStore store, ListForm owner, DateTime? from, DateTime? to, bool? completed)
        {
            this.host = host;
            this.store = store;
            this.owner = owner;
            Text = "管理";
            ClientSize = new Size(560, 616);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Ui.Bg;
            ForeColor = Ui.TextMain;
            Font = Ui.Font(9.5F);
            AutoScaleMode = AutoScaleMode.None;
            try { Icon = Program.AppIcon; } catch { }

            Panel accent = new Panel();
            accent.BackColor = Ui.Accent;
            accent.Location = new Point(24, 24);
            accent.Size = new Size(4, 22);
            Controls.Add(accent);

            Label heading = new Label();
            heading.AutoSize = true;
            heading.Text = "管理与筛选";
            heading.Location = new Point(36, 20);
            heading.ForeColor = Ui.TextMain;
            heading.BackColor = Ui.Bg;
            heading.Font = Ui.Font(13F, FontStyle.Bold);
            Controls.Add(heading);

            Label sub = new Label();
            sub.AutoSize = true;
            sub.Text = "按日期与完成状态筛选任务，管理清单和外观主题";
            sub.Location = new Point(24, 50);
            sub.ForeColor = Ui.TextFaint;
            sub.BackColor = Ui.Bg;
            sub.Font = Ui.Font(8.5F);
            Controls.Add(sub);

            Panel cardFilter = MakeCard("筛选", 24, 86, 512, 154);
            Controls.Add(cardFilter);

            chkRange = MakeCheck("启用日期范围", 18, 44);
            chkRange.Checked = from.HasValue || to.HasValue;
            cardFilter.Controls.Add(chkRange);

            chkFrom = MakeCheck("从", 18, 78);
            chkFrom.Checked = from.HasValue;
            cardFilter.Controls.Add(chkFrom);
            dtpFrom = MakePicker(58, 72, 146);
            dtpFrom.Value = from.HasValue ? from.Value : DateTime.Today;
            cardFilter.Controls.Add(dtpFrom);

            chkTo = MakeCheck("到", 238, 78);
            chkTo.Checked = to.HasValue;
            cardFilter.Controls.Add(chkTo);
            dtpTo = MakePicker(274, 72, 146);
            dtpTo.Value = to.HasValue ? to.Value : DateTime.Today;
            cardFilter.Controls.Add(dtpTo);

            Label lblStatus = new Label();
            lblStatus.AutoSize = true;
            lblStatus.Text = "完成状态";
            lblStatus.Location = new Point(18, 112);
            lblStatus.ForeColor = Ui.TextSub;
            lblStatus.BackColor = Ui.Surface;
            lblStatus.Font = Ui.Font(9F);
            cardFilter.Controls.Add(lblStatus);

            cbStatus = new UiComboBox();
            cbStatus.DropDownStyle = ComboBoxStyle.DropDownList;
            cbStatus.Location = new Point(94, 108);
            cbStatus.Width = 130;
            cbStatus.Font = Ui.Font(9.5F);
            cbStatus.Items.AddRange(new object[] { "全部", "未完成", "已完成" });
            cbStatus.SelectedIndex = completed.HasValue ? (completed.Value ? 2 : 1) : 0;
            cardFilter.Controls.Add(cbStatus);

            Button btnApply = Ui.PrimaryButton("应用筛选");
            btnApply.Size = new Size(94, 32);
            btnApply.Location = new Point(512 - 18 - 76 - 8 - 94, 102);
            btnApply.Click += delegate { ApplyFilters(); };
            cardFilter.Controls.Add(btnApply);

            Button btnReset = Ui.FlatButton("重置");
            btnReset.Size = new Size(76, 32);
            btnReset.Location = new Point(512 - 18 - 76, 102);
            btnReset.Click += delegate
            {
                chkRange.Checked = false;
                chkFrom.Checked = false;
                chkTo.Checked = false;
                cbStatus.SelectedIndex = 0;
                ApplyFilters();
            };
            cardFilter.Controls.Add(btnReset);

            Panel cardLists = MakeCard("清单", 24, 250, 512, 248);
            Controls.Add(cardLists);

            Panel listFrame = new Panel();
            listFrame.Location = new Point(18, 44);
            listFrame.Size = new Size(322, 156);
            listFrame.BackColor = Ui.InputBg;
            listFrame.Resize += delegate
            {
                if (listFrame.Width <= 0 || listFrame.Height <= 0) return;
                using (GraphicsPath gp = Ui.RoundRect(new Rectangle(0, 0, listFrame.Width, listFrame.Height), 6))
                {
                    Region old = listFrame.Region;
                    listFrame.Region = new Region(gp);
                    if (old != null) old.Dispose();
                }
            };
            listFrame.Paint += delegate(object s, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath gp = Ui.RoundRect(new Rectangle(0, 0, listFrame.Width - 1, listFrame.Height - 1), 6))
                using (Pen p = new Pen(Ui.ControlBorder, 1F))
                    e.Graphics.DrawPath(p, gp);
            };
            cardLists.Controls.Add(listFrame);

            lstLists = new ListBox();
            lstLists.Location = new Point(1, 1);
            lstLists.Size = new Size(320, 154);
            lstLists.Font = Ui.Font(10F);
            lstLists.BackColor = Ui.InputBg;
            lstLists.ForeColor = Ui.TextMain;
            lstLists.BorderStyle = BorderStyle.None;
            lstLists.IntegralHeight = false;
            listFrame.Controls.Add(lstLists);

            Button btnRename = Ui.SecondaryButton("重命名");
            btnRename.Size = new Size(142, 32);
            btnRename.Location = new Point(352, 44);
            btnRename.Click += delegate { RenameSelected(); };
            cardLists.Controls.Add(btnRename);

            Button btnDelList = Ui.DangerButton("删除清单");
            btnDelList.Size = new Size(142, 32);
            btnDelList.Location = new Point(352, 84);
            btnDelList.Click += delegate { DeleteSelectedList(); };
            cardLists.Controls.Add(btnDelList);

            Button btnClear = Ui.SecondaryButton("清除已完成");
            btnClear.Size = new Size(142, 32);
            btnClear.Location = new Point(352, 132);
            btnClear.Click += delegate
            {
                owner.ClearCompletedWithUndo();
                RefreshLists();
            };
            cardLists.Controls.Add(btnClear);

            Label lblListHint = new Label();
            lblListHint.AutoSize = false;
            lblListHint.Location = new Point(18, 206);
            lblListHint.Size = new Size(476, 32);
            lblListHint.ForeColor = Ui.TextFaint;
            lblListHint.BackColor = Ui.Surface;
            lblListHint.Font = Ui.Font(8.5F);
            lblListHint.Text = "清单在新增或编辑任务时直接输入即可创建；删除清单会把其中的任务移回收件箱。";
            cardLists.Controls.Add(lblListHint);

            chkDark = MakeCheck("深色主题", 28, 514);
            chkDark.Checked = Ui.IsDark;
            chkDark.CheckedChanged += delegate
            {
                string theme = chkDark.Checked ? "dark" : "light";
                host.Config.Theme = theme;
                host.Config.Save();
                Ui.ApplyTheme(theme);
            };
            Controls.Add(chkDark);

            lblPreview = new Label();
            lblPreview.AutoSize = false;
            lblPreview.Location = new Point(216, 514);
            lblPreview.Size = new Size(320, 22);
            lblPreview.ForeColor = Ui.TextFaint;
            lblPreview.BackColor = Ui.Bg;
            lblPreview.Font = Ui.Font(8.5F);
            lblPreview.TextAlign = ContentAlignment.MiddleRight;
            lblPreview.Text = "主题切换在关闭管理窗口后生效";
            Controls.Add(lblPreview);

            Button btnClose = Ui.PrimaryButton("完成");
            btnClose.Size = new Size(92, 36);
            btnClose.Location = new Point(ClientSize.Width - 24 - 92, ClientSize.Height - 24 - 36);
            btnClose.Click += delegate { Close(); };
            Controls.Add(btnClose);

            RefreshLists();
        }

        Panel MakeCard(string title, int x, int y, int w, int h)
        {
            Panel p = new Panel();
            p.Location = new Point(x, y);
            p.Size = new Size(w, h);
            p.BackColor = Ui.Surface;
            p.Resize += delegate
            {
                if (p.Width <= 0 || p.Height <= 0) return;
                using (GraphicsPath gp = Ui.RoundRect(new Rectangle(0, 0, p.Width, p.Height), 10))
                {
                    Region old = p.Region;
                    p.Region = new Region(gp);
                    if (old != null) old.Dispose();
                }
            };
            p.Paint += delegate(object s, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath gp = Ui.RoundRect(new Rectangle(0, 0, p.Width - 1, p.Height - 1), 10))
                using (Pen pen = new Pen(Ui.Border, 1F))
                    e.Graphics.DrawPath(pen, gp);
            };
            Label lbl = new Label();
            lbl.AutoSize = true;
            lbl.Text = title;
            lbl.Location = new Point(18, 14);
            lbl.ForeColor = Ui.TextMain;
            lbl.BackColor = Ui.Surface;
            lbl.Font = Ui.Font(10F, FontStyle.Bold);
            p.Controls.Add(lbl);
            return p;
        }

        CheckBox MakeCheck(string text, int x, int y)
        {
            CheckBox c = new CheckBox();
            c.Text = text;
            c.AutoSize = true;
            c.Location = new Point(x, y);
            c.BackColor = Ui.Surface;
            c.ForeColor = Ui.TextMain;
            c.Font = Ui.Font(9F);
            return c;
        }

        UiDatePicker MakePicker(int x, int y, int w)
        {
            UiDatePicker d = new UiDatePicker();
            d.Location = new Point(x, y);
            d.Size = new Size(w, 30);
            d.Font = Ui.Font(9.5F);
            return d;
        }

        void RefreshLists()
        {
            string cur = lstLists.SelectedItem as string;
            lstLists.Items.Clear();
            foreach (string l in store.GetLists()) lstLists.Items.Add(l);
            if (cur != null)
            {
                int idx = lstLists.Items.IndexOf(cur);
                if (idx >= 0) lstLists.SelectedIndex = idx;
            }
        }

        void ApplyFilters()
        {
            DateTime? from = null, to = null;
            if (chkRange.Checked)
            {
                if (chkFrom.Checked) from = dtpFrom.Value.Date;
                if (chkTo.Checked) to = dtpTo.Value.Date;
            }
            bool? completed = null;
            if (cbStatus.SelectedIndex == 1) completed = false;
            else if (cbStatus.SelectedIndex == 2) completed = true;
            owner.ApplyManageFilters(from, to, completed);
        }

        static string AskText(Form owner, string title, string prompt, string initial)
        {
            Form f = new Form();
            f.Text = title;
            f.ClientSize = new Size(380, 166);
            f.StartPosition = FormStartPosition.CenterParent;
            f.FormBorderStyle = FormBorderStyle.FixedDialog;
            f.MaximizeBox = false;
            f.MinimizeBox = false;
            f.ShowInTaskbar = false;
            f.BackColor = Ui.Bg;
            f.ForeColor = Ui.TextMain;
            f.Font = Ui.Font(9.5F);
            f.AutoScaleMode = AutoScaleMode.None;

            Panel accent = new Panel();
            accent.BackColor = Ui.Accent;
            accent.Location = new Point(24, 22);
            accent.Size = new Size(4, 20);
            f.Controls.Add(accent);

            Label heading = new Label();
            heading.AutoSize = true;
            heading.Text = title;
            heading.Location = new Point(36, 18);
            heading.ForeColor = Ui.TextMain;
            heading.BackColor = Ui.Bg;
            heading.Font = Ui.Font(11F, FontStyle.Bold);
            f.Controls.Add(heading);

            Label l = new Label();
            l.AutoSize = true;
            l.Text = prompt;
            l.Location = new Point(24, 52);
            l.ForeColor = Ui.TextSub;
            l.BackColor = Ui.Bg;
            l.Font = Ui.Font(9F);
            f.Controls.Add(l);

            TextBox t = new TextBox();
            t.Location = new Point(24, 78);
            t.Size = new Size(332, 28);
            t.Text = initial ?? "";
            t.Font = Ui.Font(10F);
            t.BorderStyle = BorderStyle.FixedSingle;
            Ui.StyleInput(t);
            f.Controls.Add(t);

            Button ok = Ui.PrimaryButton("确定");
            ok.Size = new Size(80, 32);
            ok.Location = new Point(380 - 24 - 80, 118);
            ok.Click += delegate { f.DialogResult = DialogResult.OK; f.Close(); };
            f.Controls.Add(ok);

            Button cancel = Ui.FlatButton("取消");
            cancel.Size = new Size(80, 32);
            cancel.Location = new Point(ok.Left - 8 - 80, 118);
            cancel.Click += delegate { f.DialogResult = DialogResult.Cancel; f.Close(); };
            f.Controls.Add(cancel);

            f.AcceptButton = ok;
            f.CancelButton = cancel;
            f.Shown += delegate { t.Focus(); t.SelectAll(); };
            string res = null;
            if (f.ShowDialog(owner) == DialogResult.OK) res = t.Text.Trim();
            f.Dispose();
            return res;
        }

        void RenameSelected()
        {
            string cur = lstLists.SelectedItem as string;
            if (string.IsNullOrEmpty(cur)) return;
            string next = AskText(this, "重命名清单", "新的清单名称：", cur);
            if (string.IsNullOrEmpty(next) || next == cur) return;
            store.RenameList(cur, next);
            host.SaveStore();
            RefreshLists();
            owner.RebuildFilterControls();
            owner.RefreshList();
        }

        void DeleteSelectedList()
        {
            string cur = lstLists.SelectedItem as string;
            if (string.IsNullOrEmpty(cur)) return;
            DialogResult r = MessageBox.Show(this, "删除清单“" + cur + "”？\n其中的任务会移回收件箱。", "管理",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (r != DialogResult.Yes) return;
            store.DeleteList(cur);
            host.SaveStore();
            RefreshLists();
            owner.RebuildFilterControls();
            owner.RefreshList();
        }
    }
}
