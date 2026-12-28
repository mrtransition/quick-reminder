using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using QuickReminder.Core;

namespace QuickReminder.UI
{
    static class Ui
    {
        static bool dark;
        static bool initialized;

        public static bool IsDark { get { return dark; } }
        public static Color Accent { get { return dark ? Color.FromArgb(129, 140, 248) : Color.FromArgb(79, 70, 229); } }
        public static Color AccentDark { get { return dark ? Color.FromArgb(99, 102, 241) : Color.FromArgb(67, 56, 202); } }
        public static Color AccentPressed { get { return dark ? Color.FromArgb(79, 70, 229) : Color.FromArgb(55, 48, 163); } }
        public static Color TextMain { get { return dark ? Color.FromArgb(226, 232, 240) : Color.FromArgb(15, 23, 42); } }
        public static Color TextSub { get { return dark ? Color.FromArgb(148, 163, 184) : Color.FromArgb(100, 116, 139); } }
        public static Color TextFaint { get { return dark ? Color.FromArgb(100, 116, 139) : Color.FromArgb(148, 163, 184); } }
        public static Color Line { get { return dark ? Color.FromArgb(51, 65, 85) : Color.FromArgb(226, 232, 240); } }
        public static Color Border { get { return dark ? Color.FromArgb(71, 85, 105) : Color.FromArgb(203, 213, 225); } }
        public static Color Bg { get { return dark ? Color.FromArgb(15, 23, 42) : Color.White; } }
        public static Color Panel { get { return dark ? Color.FromArgb(30, 41, 59) : Color.FromArgb(248, 250, 252); } }
        public static Color InputBg { get { return dark ? Color.FromArgb(30, 41, 59) : Color.White; } }
        public static Color HoverBg { get { return dark ? Color.FromArgb(51, 65, 85) : Color.FromArgb(241, 245, 249); } }
        public static Color PressedBg { get { return dark ? Color.FromArgb(71, 85, 105) : Color.FromArgb(226, 232, 240); } }
        public static Color SelectedBg { get { return dark ? Color.FromArgb(49, 46, 129) : Color.FromArgb(238, 242, 255); } }
        public const string FontName = "Microsoft YaHei UI";

        public static void ApplyTheme(string theme)
        {
            dark = string.Equals((theme ?? "").Trim(), "dark", StringComparison.OrdinalIgnoreCase);
            initialized = true;
        }

        public static void EnsureInit(Config cfg)
        {
            if (initialized) return;
            ApplyTheme(cfg == null ? "light" : cfg.Theme);
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        public static void SetCue(TextBox tb, string text)
        {
            try { SendMessage(tb.Handle, 0x1501, (IntPtr)1, text); } catch { }
        }

        public static GraphicsPath RoundRect(Rectangle r, int radius)
        {
            int d = radius * 2;
            if (d > r.Height) d = r.Height;
            if (d > r.Width) d = r.Width;
            GraphicsPath gp = new GraphicsPath();
            gp.AddArc(r.X, r.Y, d, d, 180, 90);
            gp.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            gp.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            gp.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            gp.CloseFigure();
            return gp;
        }

        public static Button FlatButton(string text)
        {
            Button b = new Button();
            b.Text = text;
            b.FlatStyle = FlatStyle.Flat;
            b.BackColor = Bg;
            b.ForeColor = TextMain;
            b.Font = new Font(FontName, 9.5F);
            b.FlatAppearance.BorderColor = Border;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.MouseOverBackColor = HoverBg;
            b.FlatAppearance.MouseDownBackColor = PressedBg;
            b.UseVisualStyleBackColor = false;
            b.Cursor = Cursors.Hand;
            b.TabStop = false;
            return b;
        }

        public static Button PrimaryButton(string text)
        {
            Button b = new Button();
            b.Text = text;
            b.FlatStyle = FlatStyle.Flat;
            b.BackColor = Accent;
            b.ForeColor = Color.White;
            b.Font = new Font(FontName, 9.5F);
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = AccentDark;
            b.FlatAppearance.MouseDownBackColor = AccentPressed;
            b.UseVisualStyleBackColor = false;
            b.Cursor = Cursors.Hand;
            b.TabStop = false;
            return b;
        }

        public static void StyleInput(Control c)
        {
            c.BackColor = InputBg;
            c.ForeColor = TextMain;
        }
    }
}
