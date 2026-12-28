using System;
using System.Drawing;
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
        DateTimePicker dtpFrom, dtpTo;
        ComboBox cbStatus;
        ListBox lstLists;
        Label lblPreview;

        public ManageForm(TrayHost host, TaskStore store, ListForm owner, DateTime? from, DateTime? to, bool? completed)
        {
            this.host = host;
            this.store = store;
            this.owner = owner;
            Text = "管理";
            ClientSize = new Size(520, 480);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Ui.Bg;
            ForeColor = Ui.TextMain;
            Font = new Font(Ui.FontName, 9.5F);

            GroupBox grpFilter = MakeGroup("筛选与视图", 14, 12, 492, 118);
            Controls.Add(grpFilter);

            chkRange = MakeCheck("启用日期范围", 16, 24);
            chkRange.Checked = from.HasValue || to.HasValue;
            grpFilter.Controls.Add(chkRange);

            chkFrom = MakeCheck("从", 16, 54);
            chkFrom.Checked = from.HasValue;
            grpFilter.Controls.Add(chkFrom);
            dtpFrom = new DateTimePicker();
            dtpFrom.Format = DateTimePickerFormat.Custom;
            dtpFrom.CustomFormat = "yyyy-MM-dd";
            dtpFrom.Location = new Point(92, 50);
            dtpFrom.Width = 120;
            dtpFrom.Value = from.HasValue ? from.Value : DateTime.Today;
            grpFilter.Controls.Add(dtpFrom);

            chkTo = MakeCheck("到", 230, 54);
            chkTo.Checked = to.HasValue;
            grpFilter.Controls.Add(chkTo);
            dtpTo = new DateTimePicker();
            dtpTo.Format = DateTimePickerFormat.Custom;
            dtpTo.CustomFormat = "yyyy-MM-dd";
            dtpTo.Location = new Point(306, 50);
            dtpTo.Width = 120;
            dtpTo.Value = to.HasValue ? to.Value : DateTime.Today;
            grpFilter.Controls.Add(dtpTo);

            Label lblStatus = new Label();
            lblStatus.AutoSize = true;
            lblStatus.Text = "完成状态";
            lblStatus.Location = new Point(16, 84);
            lblStatus.ForeColor = Ui.TextSub;
            lblStatus.BackColor = Ui.Bg;
            grpFilter.Controls.Add(lblStatus);

            cbStatus = new ComboBox();
            cbStatus.DropDownStyle = ComboBoxStyle.DropDownList;
            cbStatus.FlatStyle = FlatStyle.Flat;
            cbStatus.Location = new Point(92, 80);
            cbStatus.Width = 120;
            cbStatus.Font = new Font(Ui.FontName, 9.5F);
            cbStatus.BackColor = Ui.InputBg;
            cbStatus.ForeColor = Ui.TextMain;
            cbStatus.Items.AddRange(new object[] { "全部", "未完成", "已完成" });
            cbStatus.SelectedIndex = completed.HasValue ? (completed.Value ? 2 : 1) : 0;
            grpFilter.Controls.Add(cbStatus);

            Button btnApply = Ui.FlatButton("应用筛选");
            btnApply.Size = new Size(92, 28);
            btnApply.Location = new Point(230, 78);
            btnApply.Click += delegate { ApplyFilters(); };
            grpFilter.Controls.Add(btnApply);

            Button btnReset = Ui.FlatButton("重置");
            btnReset.Size = new Size(64, 28);
            btnReset.Location = new Point(330, 78);
            btnReset.Click += delegate
            {
                chkRange.Checked = false;
                chkFrom.Checked = false;
                chkTo.Checked = false;
                cbStatus.SelectedIndex = 0;
                ApplyFilters();
            };
            grpFilter.Controls.Add(btnReset);

            GroupBox grpLists = MakeGroup("清单", 14, 140, 492, 230);
            Controls.Add(grpLists);

            lstLists = new ListBox();
            lstLists.Location = new Point(16, 24);
            lstLists.Size = new Size(300, 160);
            lstLists.Font = new Font(Ui.FontName, 10F);
            lstLists.BackColor = Ui.InputBg;
            lstLists.ForeColor = Ui.TextMain;
            lstLists.BorderStyle = BorderStyle.FixedSingle;
            grpLists.Controls.Add(lstLists);

            Button btnRename = Ui.FlatButton("重命名");
            btnRename.Size = new Size(150, 28);
            btnRename.Location = new Point(330, 24);
            btnRename.Click += delegate { RenameSelected(); };
            grpLists.Controls.Add(btnRename);

            Button btnDelList = Ui.FlatButton("删除清单");
            btnDelList.Size = new Size(150, 28);
            btnDelList.Location = new Point(330, 60);
            btnDelList.Click += delegate { DeleteSelectedList(); };
            grpLists.Controls.Add(btnDelList);

            Button btnClear = Ui.FlatButton("清除已完成");
            btnClear.Size = new Size(150, 28);
            btnClear.Location = new Point(330, 104);
            btnClear.Click += delegate
            {
                owner.ClearCompletedWithUndo();
                RefreshLists();
            };
            grpLists.Controls.Add(btnClear);

            Label lblListHint = new Label();
            lblListHint.AutoSize = false;
            lblListHint.Location = new Point(16, 190);
            lblListHint.Size = new Size(460, 30);
            lblListHint.ForeColor = Ui.TextFaint;
            lblListHint.BackColor = Ui.Bg;
            lblListHint.Font = new Font(Ui.FontName, 8.5F);
            lblListHint.Text = "清单在新增/编辑任务时直接输入即可创建；删除清单会把其中的任务移回收件箱。";
            grpLists.Controls.Add(lblListHint);

            chkDark = MakeCheck("深色主题", 18, 384);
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
            lblPreview.Location = new Point(140, 386);
            lblPreview.Size = new Size(360, 22);
            lblPreview.ForeColor = Ui.TextFaint;
            lblPreview.BackColor = Ui.Bg;
            lblPreview.Font = new Font(Ui.FontName, 8.5F);
            lblPreview.TextAlign = ContentAlignment.MiddleRight;
            lblPreview.Text = "主题切换在关闭管理窗口后生效";
            Controls.Add(lblPreview);

            Button btnClose = Ui.PrimaryButton("完成");
            btnClose.Size = new Size(84, 30);
            btnClose.Location = new Point(ClientSize.Width - 14 - 84, ClientSize.Height - 48);
            btnClose.Click += delegate { Close(); };
            Controls.Add(btnClose);

            RefreshLists();
        }

        GroupBox MakeGroup(string title, int x, int y, int w, int h)
        {
            GroupBox g = new GroupBox();
            g.Text = title;
            g.Location = new Point(x, y);
            g.Size = new Size(w, h);
            g.BackColor = Ui.Bg;
            g.ForeColor = Ui.TextSub;
            g.Font = new Font(Ui.FontName, 9F);
            return g;
        }

        CheckBox MakeCheck(string text, int x, int y)
        {
            CheckBox c = new CheckBox();
            c.Text = text;
            c.AutoSize = true;
            c.Location = new Point(x, y);
            c.BackColor = Ui.Bg;
            c.ForeColor = Ui.TextMain;
            c.Font = new Font(Ui.FontName, 9F);
            return c;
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
            f.ClientSize = new Size(340, 128);
            f.StartPosition = FormStartPosition.CenterParent;
            f.FormBorderStyle = FormBorderStyle.FixedDialog;
            f.MaximizeBox = false;
            f.MinimizeBox = false;
            f.ShowInTaskbar = false;
            f.BackColor = Ui.Bg;
            f.ForeColor = Ui.TextMain;
            f.Font = new Font(Ui.FontName, 9.5F);
            Label l = new Label();
            l.AutoSize = true;
            l.Text = prompt;
            l.Location = new Point(14, 14);
            l.ForeColor = Ui.TextSub;
            l.BackColor = Ui.Bg;
            f.Controls.Add(l);
            TextBox t = new TextBox();
            t.Location = new Point(14, 42);
            t.Size = new Size(310, 26);
            t.Text = initial ?? "";
            t.Font = new Font(Ui.FontName, 9.5F);
            Ui.StyleInput(t);
            f.Controls.Add(t);
            Button ok = Ui.PrimaryButton("确定");
            ok.Size = new Size(76, 28);
            ok.Location = new Point(340 - 14 - 76, 86);
            ok.Click += delegate { f.DialogResult = DialogResult.OK; f.Close(); };
            f.Controls.Add(ok);
            Button cancel = Ui.FlatButton("取消");
            cancel.Size = new Size(76, 28);
            cancel.Location = new Point(ok.Left - 8 - 76, 86);
            cancel.Click += delegate { f.DialogResult = DialogResult.Cancel; f.Close(); };
            f.Controls.Add(cancel);
            f.AcceptButton = ok;
            f.CancelButton = cancel;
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
