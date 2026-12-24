using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using QuickReminder.Core;

namespace QuickReminder.UI
{
    public class ReminderPopup : Form
    {
        readonly Timer closeTimer;
        readonly Label lblTitle;
        readonly Label lblText;
        Action onOpen;

        public ReminderPopup()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(360, 148);
            BackColor = Color.White;
            Font = new Font(Ui.FontName, 9.5F);
            DoubleBuffered = true;

            Label bar = new Label();
            bar.BackColor = Ui.Accent;
            bar.Location = new Point(0, 0);
            bar.Size = new Size(6, Height);
            Controls.Add(bar);

            lblTitle = new Label();
            lblTitle.Font = new Font(Ui.FontName, 11F, FontStyle.Bold);
            lblTitle.ForeColor = Ui.TextMain;
            lblTitle.BackColor = Color.Transparent;
            lblTitle.Location = new Point(24, 18);
            lblTitle.Size = new Size(316, 28);
            lblTitle.AutoEllipsis = true;
            Controls.Add(lblTitle);

            lblText = new Label();
            lblText.ForeColor = Ui.TextSub;
            lblText.BackColor = Color.Transparent;
            lblText.Location = new Point(24, 50);
            lblText.Size = new Size(316, 44);
            lblText.AutoEllipsis = true;
            Controls.Add(lblText);

            Button btnOpen = Ui.PrimaryButton("查看全部");
            btnOpen.Location = new Point(24, 102);
            btnOpen.Size = new Size(96, 32);
            btnOpen.Click += delegate { Hide(); if (onOpen != null) onOpen(); };
            Controls.Add(btnOpen);

            Button btnClose = Ui.FlatButton("知道了");
            btnClose.Location = new Point(130, 102);
            btnClose.Size = new Size(84, 32);
            btnClose.Click += delegate { Hide(); };
            Controls.Add(btnClose);

            closeTimer = new Timer();
            closeTimer.Interval = 30000;
            closeTimer.Tick += delegate { closeTimer.Stop(); Hide(); };

            MouseEnter += delegate { closeTimer.Stop(); };
            MouseLeave += delegate { closeTimer.Start(); };
            foreach (Control c in Controls)
            {
                c.MouseEnter += delegate { closeTimer.Stop(); };
                c.MouseLeave += delegate { closeTimer.Start(); };
            }
            Click += delegate { Hide(); };
            lblTitle.Click += delegate { Hide(); if (onOpen != null) onOpen(); };
            lblText.Click += delegate { Hide(); if (onOpen != null) onOpen(); };
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen p = new Pen(Ui.Accent))
            using (GraphicsPath gp = Ui.RoundRect(new Rectangle(0, 0, Width - 1, Height - 1), 10))
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen border = new Pen(Ui.Line))
                    e.Graphics.DrawPath(border, gp);
            }
        }

        public void ShowReminder(string title, string text, Action openAction)
        {
            onOpen = openAction;
            lblTitle.Text = title ?? "";
            lblText.Text = text ?? "";
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(wa.Right - Width - 16, wa.Bottom - Height - 16);
            if (!Visible) Show();
            TopMost = true;
            closeTimer.Stop();
            closeTimer.Start();
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) closeTimer.Dispose();
            base.Dispose(disposing);
        }
    }
}
