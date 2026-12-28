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
        readonly Label lblCaption;
        readonly Label lblTitle;
        readonly Label lblText;
        Action onOpen;
        int elapsedMs;
        bool paused;
        const int DurationMs = 30000;

        public ReminderPopup()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(400, 180);
            BackColor = Ui.Surface;
            Font = Ui.Font(9.5F);
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            lblCaption = new Label();
            lblCaption.AutoSize = false;
            lblCaption.Font = Ui.Font(8.5F, FontStyle.Bold);
            lblCaption.ForeColor = Ui.Accent;
            lblCaption.BackColor = Ui.Surface;
            lblCaption.Location = new Point(28, 16);
            lblCaption.Size = new Size(200, 18);
            lblCaption.Text = "提醒";
            lblCaption.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblCaption);

            lblTitle = new Label();
            lblTitle.Font = Ui.Font(12F, FontStyle.Bold);
            lblTitle.ForeColor = Ui.TextMain;
            lblTitle.BackColor = Ui.Surface;
            lblTitle.Location = new Point(28, 38);
            lblTitle.Size = new Size(344, 30);
            lblTitle.AutoEllipsis = true;
            lblTitle.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblTitle);

            lblText = new Label();
            lblText.ForeColor = Ui.TextSub;
            lblText.BackColor = Ui.Surface;
            lblText.Font = Ui.Font(9.5F);
            lblText.Location = new Point(28, 72);
            lblText.Size = new Size(344, 42);
            lblText.AutoEllipsis = true;
            lblText.TextAlign = ContentAlignment.TopLeft;
            Controls.Add(lblText);

            Button btnOpen = Ui.PrimaryButton("查看全部");
            btnOpen.Location = new Point(28, 126);
            btnOpen.Size = new Size(100, 34);
            btnOpen.Click += delegate { Hide(); if (onOpen != null) onOpen(); };
            Controls.Add(btnOpen);

            Button btnClose = Ui.FlatButton("知道了");
            btnClose.Location = new Point(136, 126);
            btnClose.Size = new Size(84, 34);
            btnClose.Click += delegate { Hide(); };
            Controls.Add(btnClose);

            closeTimer = new Timer();
            closeTimer.Interval = 100;
            closeTimer.Tick += delegate
            {
                if (paused) return;
                elapsedMs += 100;
                if (elapsedMs >= DurationMs)
                {
                    closeTimer.Stop();
                    Hide();
                    return;
                }
                Invalidate(new Rectangle(0, Height - 12, Width, 12));
            };

            MouseEnter += delegate { paused = true; };
            MouseLeave += delegate { paused = false; };
            foreach (Control c in Controls)
            {
                c.MouseEnter += delegate { paused = true; };
                c.MouseLeave += delegate { paused = false; };
            }
            Click += delegate { Hide(); };
            lblTitle.Click += delegate { Hide(); if (onOpen != null) onOpen(); };
            lblText.Click += delegate { Hide(); if (onOpen != null) onOpen(); };
            Resize += delegate
            {
                if (Width <= 0 || Height <= 0) return;
                using (GraphicsPath gp = Ui.RoundRect(new Rectangle(0, 0, Width, Height), 14))
                {
                    Region old = Region;
                    Region = new Region(gp);
                    if (old != null) old.Dispose();
                }
            };
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle border = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath gp = Ui.RoundRect(border, 14))
            {
                using (Pen p = new Pen(Ui.Border, 1F))
                    g.DrawPath(p, gp);
            }
            using (SolidBrush b = new SolidBrush(Ui.Accent))
                Ui.FillRound(g, new Rectangle(10, 18, 4, 20), 2, Ui.Accent);

            float remain = 1F - (float)elapsedMs / DurationMs;
            if (remain < 0F) remain = 0F;
            int trackW = Width - 56;
            Rectangle track = new Rectangle(28, Height - 9, trackW, 3);
            Ui.FillRound(g, track, 2, Ui.Line);
            int barW = (int)(trackW * remain);
            if (barW > 0) Ui.FillRound(g, new Rectangle(28, Height - 9, barW, 3), 2, Ui.Accent);
        }

        public void ShowReminder(string title, string text, Action openAction)
        {
            onOpen = openAction;
            lblTitle.Text = title ?? "";
            lblText.Text = text ?? "";
            Screen scr = Screen.FromPoint(Cursor.Position);
            Rectangle wa = scr.WorkingArea;
            Location = new Point(wa.Right - Width - 20, wa.Bottom - Height - 20);
            if (!Visible) Show();
            TopMost = true;
            elapsedMs = 0;
            paused = false;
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
