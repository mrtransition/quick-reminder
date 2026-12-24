using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using QuickReminder.Core;

namespace QuickReminder.UI
{
    public class QuickAddForm : Form
    {
        TextBox txt;
        Label preview;
        Label hint;
        Panel sep;
        public event Action<string> Submitted;

        [DllImport("user32.dll")]
        static extern bool SetForegroundWindow(IntPtr hWnd);

        public QuickAddForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            BackColor = Ui.Accent;
            Padding = new Padding(1);
            ClientSize = new Size(560, 96);
            AutoScaleMode = AutoScaleMode.None;
            Font = new Font(Ui.FontName, 10F);
            try { Icon = Program.AppIcon; } catch { }

            Panel inner = new Panel();
            inner.Dock = DockStyle.Fill;
            inner.BackColor = Color.White;
            inner.Margin = new Padding(0);
            Controls.Add(inner);

            txt = new TextBox();
            txt.BorderStyle = BorderStyle.None;
            txt.Font = new Font(Ui.FontName, 14F);
            txt.ForeColor = Ui.TextMain;
            txt.BackColor = Color.White;
            txt.Location = new Point(18, 14);
            txt.Width = 520;
            inner.Controls.Add(txt);
            txt.KeyDown += Txt_KeyDown;
            txt.TextChanged += Txt_TextChanged;

            sep = new Panel();
            sep.Height = 1;
            sep.BackColor = Ui.Line;
            sep.Location = new Point(18, 52);
            sep.Width = 520;
            inner.Controls.Add(sep);

            preview = new Label();
            preview.AutoSize = false;
            preview.AutoEllipsis = true;
            preview.Location = new Point(18, 60);
            preview.Size = new Size(360, 22);
            preview.Font = new Font(Ui.FontName, 9F);
            preview.ForeColor = Ui.TextSub;
            preview.BackColor = Color.White;
            preview.Text = "";
            preview.TextAlign = ContentAlignment.MiddleLeft;
            inner.Controls.Add(preview);

            hint = new Label();
            hint.AutoSize = false;
            hint.Location = new Point(388, 60);
            hint.Size = new Size(150, 22);
            hint.Font = new Font(Ui.FontName, 8.5F);
            hint.ForeColor = Ui.TextFaint;
            hint.BackColor = Color.White;
            hint.Text = "Enter 保存 · Esc 取消";
            hint.TextAlign = ContentAlignment.MiddleRight;
            inner.Controls.Add(hint);

            inner.Resize += delegate
            {
                int w = inner.ClientSize.Width;
                txt.Width = w - 36;
                sep.Width = w - 36;
                hint.Left = w - 18 - hint.Width;
                preview.Width = hint.Left - 18 - 8;
            };
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Ui.SetCue(txt, "记点什么… 例如：明天 9:00 交报告");
        }

        public void Popup()
        {
            Screen scr = Screen.FromPoint(Cursor.Position);
            Rectangle wa = scr.WorkingArea;
            int x = wa.Left + (wa.Width - Width) / 2;
            int y = wa.Top + (int)(wa.Height * 0.24);
            Location = new Point(x, y);
            txt.TextChanged -= Txt_TextChanged;
            txt.Text = "";
            txt.TextChanged += Txt_TextChanged;
            if (!Visible) Show();
            TopMost = true;
            Activate();
            try { SetForegroundWindow(Handle); } catch { }
            txt.Focus();
            UpdatePreview();
        }

        void HidePopup()
        {
            txt.TextChanged -= Txt_TextChanged;
            txt.Text = "";
            txt.TextChanged += Txt_TextChanged;
            Hide();
        }

        void Txt_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Submit();
            }
            else if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                HidePopup();
            }
        }

        void Submit()
        {
            string text = txt.Text.Trim();
            if (text.Length == 0)
            {
                HidePopup();
                return;
            }
            if (Submitted != null) Submitted(text);
            HidePopup();
        }

        void Txt_TextChanged(object sender, EventArgs e)
        {
            UpdatePreview();
        }

        void UpdatePreview()
        {
            string text = txt.Text.Trim();
            if (text.Length == 0)
            {
                preview.ForeColor = Ui.TextFaint;
                preview.Text = "随记 · 不设提醒";
                return;
            }
            ParsedInput p = TimeParser.Parse(text, DateTime.Now);
            if (p.Due.HasValue && p.Content.Length > 0)
            {
                string when = TimeParser.DescribeDue(p.Due.Value, DateTime.Now);
                if (p.Confidence == ParseConfidence.High)
                {
                    preview.ForeColor = Ui.Accent;
                    preview.Text = "提醒时间 " + when;
                }
                else
                {
                    preview.ForeColor = Color.FromArgb(180, 83, 9);
                    preview.Text = "默认提醒 " + when + (string.IsNullOrEmpty(p.ConfidenceHint) ? "" : " · " + p.ConfidenceHint) + "（Enter 直接保存）";
                }
            }
            else
            {
                preview.ForeColor = Ui.TextSub;
                preview.Text = string.IsNullOrEmpty(p.ConfidenceHint) ? "随记 · 不设提醒" : "随记 · " + p.ConfidenceHint;
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) HidePopup();
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (Visible && !Disposing) Hide();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                HidePopup();
                return;
            }
            base.OnFormClosing(e);
        }
    }
}
