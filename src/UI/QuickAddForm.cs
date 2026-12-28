using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using QuickReminder.Core;

namespace QuickReminder.UI
{
    public class QuickAddForm : Form
    {
        TextBox txt;
        Label caption;
        Label preview;
        Label hint;
        Label parseHint;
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
            BackColor = Ui.Surface;
            ClientSize = new Size(620, 128);
            AutoScaleMode = AutoScaleMode.None;
            Font = Ui.Font(10F);
            DoubleBuffered = true;
            try { Icon = Program.AppIcon; } catch { }

            caption = new Label();
            caption.AutoSize = false;
            caption.Location = new Point(24, 12);
            caption.Size = new Size(200, 20);
            caption.Font = Ui.Font(8.5F, FontStyle.Bold);
            caption.ForeColor = Ui.Accent;
            caption.BackColor = Ui.Surface;
            caption.Text = "快速记录";
            caption.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(caption);

            hint = new Label();
            hint.AutoSize = false;
            hint.Location = new Point(416, 12);
            hint.Size = new Size(180, 20);
            hint.Font = Ui.Font(8.5F);
            hint.ForeColor = Ui.TextFaint;
            hint.BackColor = Ui.Surface;
            hint.Text = "Enter 保存 · Esc 取消";
            hint.TextAlign = ContentAlignment.MiddleRight;
            Controls.Add(hint);

            txt = new TextBox();
            txt.BorderStyle = BorderStyle.None;
            txt.Font = Ui.Font(15F);
            txt.ForeColor = Ui.TextMain;
            txt.BackColor = Ui.Surface;
            txt.Location = new Point(24, 40);
            txt.Width = 572;
            Controls.Add(txt);
            txt.KeyDown += Txt_KeyDown;
            txt.TextChanged += Txt_TextChanged;

            sep = new Panel();
            sep.Height = 1;
            sep.BackColor = Ui.Border;
            sep.Location = new Point(24, 82);
            sep.Width = 572;
            Controls.Add(sep);

            preview = new Label();
            preview.AutoSize = false;
            preview.AutoEllipsis = true;
            preview.Location = new Point(24, 92);
            preview.Size = new Size(410, 24);
            preview.Font = Ui.Font(9.5F);
            preview.ForeColor = Ui.TextSub;
            preview.BackColor = Ui.Surface;
            preview.Text = "";
            preview.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(preview);

            parseHint = new Label();
            parseHint.AutoSize = false;
            parseHint.Location = new Point(440, 92);
            parseHint.Size = new Size(156, 24);
            parseHint.Font = Ui.Font(8.5F);
            parseHint.ForeColor = Ui.TextFaint;
            parseHint.BackColor = Ui.Surface;
            parseHint.Text = "写不写时间都可以";
            parseHint.TextAlign = ContentAlignment.MiddleRight;
            Controls.Add(parseHint);

            Resize += delegate { LayoutChildren(); };
            LayoutChildren();
        }

        void LayoutChildren()
        {
            int w = ClientSize.Width;
            hint.Left = w - 24 - hint.Width;
            txt.Width = w - 48;
            sep.Width = w - 48;
            parseHint.Left = w - 24 - parseHint.Width;
            preview.Width = Math.Max(120, parseHint.Left - 12 - 24);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Width <= 0 || Height <= 0) return;
            using (GraphicsPath gp = Ui.RoundRect(new Rectangle(0, 0, Width, Height), 14))
            {
                Region old = Region;
                Region = new Region(gp);
                if (old != null) old.Dispose();
            }
            Invalidate();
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

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath gp = Ui.RoundRect(r, 14))
            using (Pen p = new Pen(Ui.Accent, 2F))
                g.DrawPath(p, gp);
            using (SolidBrush b = new SolidBrush(Ui.Accent))
                Ui.FillRound(g, new Rectangle(10, 14, 4, 18), 2, Ui.Accent);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Ui.SetCue(txt, "记点什么，例如：明天 9:00 交报告");
        }

        public void Popup()
        {
            Screen scr = Screen.FromPoint(Cursor.Position);
            Rectangle wa = scr.WorkingArea;
            int x = wa.Left + (wa.Width - Width) / 2;
            int y = wa.Top + (int)(wa.Height * 0.22);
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
                    preview.Text = "提醒时间  " + when;
                }
                else
                {
                    preview.ForeColor = Ui.Warning;
                    preview.Text = "默认提醒  " + when + (string.IsNullOrEmpty(p.ConfidenceHint) ? "" : "  ·  " + p.ConfidenceHint) + "（Enter 直接保存）";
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
