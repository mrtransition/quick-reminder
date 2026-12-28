using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using QuickReminder.Core;

namespace QuickReminder.UI
{
    public class TaskEditDialog : Form
    {
        readonly TaskItem item;
        TextBox txtContent, txtDue, txtTags, txtNote;
        ComboBox cbList, cbPriority, cbRepeat, cbIcon;
        CheckBox chkDone;

        static readonly string[] PriorityLabels = new string[] { "普通", "高", "低" };
        static readonly string[] PriorityValues = new string[] { "normal", "high", "low" };
        static readonly string[] IconLabels = new string[] { "无图标", "星标", "旗标", "日历", "时钟", "清单", "爱心", "书本", "购物", "家", "工作", "邮件", "电话", "灵感", "吃药", "备注" };
        static readonly string[] IconValues = new string[] { "", "star", "flag", "calendar", "clock", "list", "heart", "book", "cart", "home", "work", "mail", "phone", "bulb", "pill", "note" };

        public TaskEditDialog(TaskItem item, TaskStore store)
        {
            this.item = item;
            Text = "编辑任务";
            ClientSize = new Size(480, 414);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Ui.Bg;
            ForeColor = Ui.TextMain;
            Font = new Font(Ui.FontName, 9.5F);

            int y = 16;
            AddLabel("内容", 18, y + 3);
            txtContent = MakeText(90, y, 370, 28);
            txtContent.Text = item.Content;
            Controls.Add(txtContent);
            y += 44;

            AddLabel("提醒时间", 18, y + 3);
            txtDue = MakeText(90, y, 220, 28);
            txtDue.Text = item.Due.HasValue ? item.Due.Value.ToString("yyyy-MM-dd HH:mm") : "";
            Controls.Add(txtDue);
            Label dueHint = new Label();
            dueHint.AutoSize = false;
            dueHint.Location = new Point(318, y + 3);
            dueHint.Size = new Size(144, 22);
            dueHint.ForeColor = Ui.TextFaint;
            dueHint.BackColor = Ui.Bg;
            dueHint.Font = new Font(Ui.FontName, 8.5F);
            dueHint.Text = "留空表示随记";
            dueHint.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(dueHint);
            y += 42;

            AddLabel("清单", 18, y + 3);
            cbList = MakeCombo(90, y, 160, ComboBoxStyle.DropDown);
            cbList.Items.Add("收件箱");
            foreach (string l in store.GetLists()) if (!cbList.Items.Contains(l)) cbList.Items.Add(l);
            cbList.Text = item.ListName.Length > 0 ? item.ListName : "收件箱";
            Controls.Add(cbList);

            AddLabel("优先级", 266, y + 3);
            cbPriority = MakeCombo(332, y, 128, ComboBoxStyle.DropDownList);
            cbPriority.Items.AddRange(PriorityLabels);
            cbPriority.SelectedIndex = item.Priority == "high" ? 1 : (item.Priority == "low" ? 2 : 0);
            Controls.Add(cbPriority);
            y += 42;

            AddLabel("重复", 18, y + 3);
            cbRepeat = MakeCombo(90, y, 160, ComboBoxStyle.DropDown);
            cbRepeat.Items.AddRange(new object[] { "不重复", "@daily 每天", "@weekly 每周", "@monthly 每月" });
            cbRepeat.Text = RepeatDisplay(item.RepeatToken);
            Controls.Add(cbRepeat);

            AddLabel("图标", 266, y + 3);
            cbIcon = MakeCombo(332, y, 128, ComboBoxStyle.DropDownList);
            cbIcon.Items.AddRange(IconLabels);
            int ii = Array.IndexOf(IconValues, item.Icon);
            cbIcon.SelectedIndex = ii >= 0 ? ii : 0;
            Controls.Add(cbIcon);
            y += 42;

            AddLabel("标签", 18, y + 3);
            txtTags = MakeText(90, y, 370, 28);
            txtTags.Text = string.Join(" ", item.Tags.ToArray());
            Controls.Add(txtTags);
            y += 42;

            AddLabel("备注", 18, y + 3);
            txtNote = new TextBox();
            txtNote.Multiline = true;
            txtNote.ScrollBars = ScrollBars.Vertical;
            txtNote.BorderStyle = BorderStyle.FixedSingle;
            txtNote.Location = new Point(90, y);
            txtNote.Size = new Size(370, 78);
            txtNote.Font = new Font(Ui.FontName, 9.5F);
            Ui.StyleInput(txtNote);
            txtNote.Text = item.Note;
            Controls.Add(txtNote);
            y += 92;

            chkDone = new CheckBox();
            chkDone.Text = "已完成";
            chkDone.AutoSize = true;
            chkDone.Location = new Point(90, y);
            chkDone.BackColor = Ui.Bg;
            chkDone.ForeColor = Ui.TextMain;
            chkDone.Checked = item.Status == 2;
            Controls.Add(chkDone);

            Button btnOk = Ui.PrimaryButton("保存");
            btnOk.Size = new Size(84, 30);
            btnOk.Location = new Point(ClientSize.Width - 18 - 84, ClientSize.Height - 46);
            btnOk.Click += BtnOk_Click;
            Controls.Add(btnOk);

            Button btnCancel = Ui.FlatButton("取消");
            btnCancel.Size = new Size(84, 30);
            btnCancel.Location = new Point(btnOk.Left - 8 - 84, ClientSize.Height - 46);
            btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(btnCancel);

            AcceptButton = btnOk;
            CancelButton = btnCancel;
        }

        void AddLabel(string text, int x, int y)
        {
            Label l = new Label();
            l.AutoSize = true;
            l.Text = text;
            l.Location = new Point(x, y);
            l.ForeColor = Ui.TextSub;
            l.BackColor = Ui.Bg;
            l.Font = new Font(Ui.FontName, 9F);
            Controls.Add(l);
        }

        TextBox MakeText(int x, int y, int w, int h)
        {
            TextBox t = new TextBox();
            t.BorderStyle = BorderStyle.FixedSingle;
            t.Location = new Point(x, y);
            t.Size = new Size(w, h);
            t.Font = new Font(Ui.FontName, 9.5F);
            Ui.StyleInput(t);
            return t;
        }

        ComboBox MakeCombo(int x, int y, int w, ComboBoxStyle style)
        {
            ComboBox c = new ComboBox();
            c.DropDownStyle = style;
            c.FlatStyle = FlatStyle.Flat;
            c.Location = new Point(x, y);
            c.Width = w;
            c.Font = new Font(Ui.FontName, 9.5F);
            c.BackColor = Ui.InputBg;
            c.ForeColor = Ui.TextMain;
            return c;
        }

        static string RepeatDisplay(string token)
        {
            token = (token ?? "").Trim().ToLowerInvariant();
            if (token.Length == 0) return "不重复";
            if (token == "@daily") return "@daily 每天";
            if (token == "@weekly" || token.StartsWith("@weekly:")) return token;
            if (token == "@monthly" || token.StartsWith("@monthly:")) return token;
            return token;
        }

        static string RepeatToken(string text)
        {
            string s = (text ?? "").Trim();
            if (s.Length == 0 || s == "不重复") return "";
            int sp = s.IndexOf(' ');
            if (sp > 0) s = s.Substring(0, sp);
            if (s.StartsWith("@")) return s;
            return "";
        }

        static bool ParseDue(string text, out DateTime? due)
        {
            due = null;
            string s = (text ?? "").Trim();
            if (s.Length == 0) return true;
            DateTime dt;
            string[] formats = new string[] { "yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss", "yyyy-M-d H:mm", "MM-dd HH:mm", "M-d HH:mm" };
            if (DateTime.TryParseExact(s, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
            {
                due = dt;
                return true;
            }
            if (DateTime.TryParse(s, CultureInfo.CurrentCulture, DateTimeStyles.None, out dt))
            {
                due = dt;
                return true;
            }
            ParsedInput p = TimeParser.Parse(s, DateTime.Now);
            if (p.Due.HasValue) { due = p.Due; return true; }
            return false;
        }

        void BtnOk_Click(object sender, EventArgs e)
        {
            if (txtContent.Text.Trim().Length == 0)
            {
                MessageBox.Show(this, "内容不能为空", "编辑任务", MessageBoxButtons.OK, MessageBoxIcon.Information);
                txtContent.Focus();
                return;
            }
            DateTime? due;
            if (!ParseDue(txtDue.Text, out due))
            {
                MessageBox.Show(this, "无法识别提醒时间，请使用 2026-12-24 09:00 这样的格式，或留空", "编辑任务", MessageBoxButtons.OK, MessageBoxIcon.Information);
                txtDue.Focus();
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        }

        public void ApplyTo(TaskItem it)
        {
            DateTime? due;
            ParseDue(txtDue.Text, out due);
            it.Content = txtContent.Text.Trim();
            it.Due = due;
            string listName = cbList.Text.Trim();
            if (listName == "收件箱") listName = "";
            it.SetMetaToken('+', listName);
            int pi = cbPriority.SelectedIndex;
            it.SetPriority(pi >= 0 && pi < PriorityValues.Length ? PriorityValues[pi] : "normal");
            it.SetMetaToken('@', RepeatToken(cbRepeat.Text));
            int ii = cbIcon.SelectedIndex;
            it.SetMetaToken('~', ii >= 0 && ii < IconValues.Length ? IconValues[ii] : "");
            List<string> tags = new List<string>();
            string[] parts = txtTags.Text.Split(new char[] { ' ', ',', '，', ';', '；', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string p in parts) tags.Add(p);
            it.SetTags(tags);
            it.SetMetaToken('$', txtNote.Text.Trim());
            it.Status = chkDone.Checked ? 2 : (it.Status == 1 ? 1 : 0);
        }
    }
}
