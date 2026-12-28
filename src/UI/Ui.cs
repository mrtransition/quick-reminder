using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using QuickReminder.Core;

namespace QuickReminder.UI
{
    public enum UiButtonVariant
    {
        Primary,
        Secondary,
        Ghost,
        Danger
    }

    public class UiButton : Button
    {
        UiButtonVariant variant;
        bool selected;
        bool hover;
        bool pressed;

        public UiButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            Font = Ui.Font(9.5F);
            Cursor = Cursors.Hand;
            Height = 32;
            BackColor = Color.Transparent;
            SetStyle(ControlStyles.Selectable, true);
        }

        public UiButton(string text, UiButtonVariant v)
            : this()
        {
            Text = text;
            variant = v;
        }

        public UiButtonVariant Variant
        {
            get { return variant; }
            set { variant = value; Invalidate(); }
        }

        public bool Selected
        {
            get { return selected; }
            set { if (selected != value) { selected = value; Invalidate(); } }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hover = false;
            pressed = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            base.OnMouseDown(mevent);
            if (mevent.Button == MouseButtons.Left) { pressed = true; Invalidate(); }
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            base.OnMouseUp(mevent);
            pressed = false;
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color parentBg = (Parent != null && Parent.BackColor.A == 255) ? Parent.BackColor : Ui.Surface;
            using (SolidBrush pb = new SolidBrush(parentBg))
                g.FillRectangle(pb, ClientRectangle);

            Color fill, border, fg;
            int borderSize = 1;
            if (selected)
            {
                fill = Ui.Accent;
                border = Ui.Accent;
                fg = Ui.OnAccent;
                borderSize = 0;
            }
            else if (variant == UiButtonVariant.Primary)
            {
                fill = pressed ? Ui.AccentPressed : (hover ? Ui.AccentHover : Ui.Accent);
                border = fill;
                fg = Ui.OnAccent;
                borderSize = 0;
            }
            else if (variant == UiButtonVariant.Danger)
            {
                fill = pressed ? Ui.DangerPressed : (hover ? Ui.DangerHover : Ui.Danger);
                border = fill;
                fg = Color.White;
                borderSize = 0;
            }
            else if (variant == UiButtonVariant.Ghost)
            {
                fill = pressed ? Ui.PressedBg : (hover ? Ui.HoverBg : parentBg);
                border = parentBg;
                fg = Ui.TextMain;
                borderSize = 0;
            }
            else
            {
                fill = pressed ? Ui.PressedBg : (hover ? Ui.HoverBg : Ui.Surface);
                border = hover ? Ui.ControlBorderHover : Ui.ControlBorder;
                fg = Ui.TextMain;
            }

            if (!Enabled)
            {
                fill = Ui.Blend(fill, parentBg, 0.55F);
                border = Ui.Blend(border, parentBg, 0.55F);
                fg = Ui.Blend(fg, parentBg, 0.45F);
            }

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            int radius = Math.Min(Ui.ControlRadius, Math.Min(r.Width, r.Height) / 2);
            using (GraphicsPath gp = Ui.RoundRect(r, radius))
            {
                using (SolidBrush b = new SolidBrush(fill))
                    g.FillPath(b, gp);
                if (borderSize > 0)
                {
                    using (Pen p = new Pen(border, borderSize))
                        g.DrawPath(p, gp);
                }
                if (Focused && ShowFocusCues)
                {
                    Rectangle fr = new Rectangle(2, 2, Width - 5, Height - 5);
                    using (GraphicsPath fgp = Ui.RoundRect(fr, Math.Max(1, radius - 2)))
                    using (Pen p = new Pen(Color.FromArgb(150, Ui.Accent), 1F))
                        g.DrawPath(p, fgp);
                }
            }

            TextRenderer.DrawText(g, Text, Font, ClientRectangle, fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    static class Ui
    {
        static bool dark;
        static bool initialized;

        public const int Space1 = 4;
        public const int Space2 = 8;
        public const int Space3 = 12;
        public const int Space4 = 16;
        public const int Space5 = 20;
        public const int Space6 = 24;
        public const int ControlRadius = 6;
        public const int CardRadius = 10;
        public const int PillRadius = 6;

        public static bool IsDark { get { return dark; } }

        public static Color Accent { get { return dark ? Color.FromArgb(129, 140, 248) : Color.FromArgb(79, 70, 229); } }
        public static Color AccentHover { get { return dark ? Color.FromArgb(165, 180, 252) : Color.FromArgb(67, 56, 202); } }
        public static Color AccentPressed { get { return dark ? Color.FromArgb(99, 102, 241) : Color.FromArgb(55, 48, 163); } }
        public static Color AccentDark { get { return AccentHover; } }
        public static Color AccentSoft { get { return dark ? Color.FromArgb(49, 46, 129) : Color.FromArgb(238, 242, 255); } }
        public static Color OnAccent { get { return dark ? Color.FromArgb(15, 23, 42) : Color.White; } }

        public static Color TextMain { get { return dark ? Color.FromArgb(241, 245, 249) : Color.FromArgb(15, 23, 42); } }
        public static Color TextSub { get { return dark ? Color.FromArgb(203, 213, 225) : Color.FromArgb(71, 85, 105); } }
        public static Color TextFaint { get { return dark ? Color.FromArgb(148, 163, 184) : Color.FromArgb(100, 116, 139); } }

        public static Color Bg { get { return dark ? Color.FromArgb(11, 18, 32) : Color.White; } }
        public static Color Surface { get { return dark ? Color.FromArgb(17, 24, 39) : Color.White; } }
        public static Color SurfaceAlt { get { return dark ? Color.FromArgb(23, 33, 50) : Color.FromArgb(248, 250, 252); } }
        public static Color Panel { get { return SurfaceAlt; } }
        public static Color InputBg { get { return dark ? Color.FromArgb(15, 23, 42) : Color.White; } }
        public static Color Line { get { return Border; } }
        public static Color Border { get { return dark ? Color.FromArgb(51, 65, 85) : Color.FromArgb(226, 232, 240); } }
        public static Color BorderStrong { get { return dark ? Color.FromArgb(71, 85, 105) : Color.FromArgb(203, 213, 225); } }
        public static Color ControlBorder { get { return dark ? Color.FromArgb(71, 85, 105) : Color.FromArgb(203, 213, 225); } }
        public static Color ControlBorderHover { get { return dark ? Color.FromArgb(100, 116, 139) : Color.FromArgb(148, 163, 184); } }
        public static Color HoverBg { get { return dark ? Color.FromArgb(30, 41, 59) : Color.FromArgb(241, 245, 249); } }
        public static Color PressedBg { get { return dark ? Color.FromArgb(51, 65, 85) : Color.FromArgb(226, 232, 240); } }
        public static Color SelectedBg { get { return AccentSoft; } }

        public static Color Danger { get { return dark ? Color.FromArgb(248, 113, 113) : Color.FromArgb(220, 38, 38); } }
        public static Color DangerHover { get { return dark ? Color.FromArgb(252, 165, 165) : Color.FromArgb(185, 28, 28); } }
        public static Color DangerPressed { get { return dark ? Color.FromArgb(239, 68, 68) : Color.FromArgb(153, 27, 27); } }
        public static Color DangerSoft { get { return dark ? Color.FromArgb(69, 26, 26) : Color.FromArgb(254, 242, 242); } }
        public static Color Warning { get { return dark ? Color.FromArgb(251, 191, 36) : Color.FromArgb(180, 83, 9); } }
        public static Color WarningSoft { get { return dark ? Color.FromArgb(69, 46, 16) : Color.FromArgb(255, 251, 235); } }
        public static Color Success { get { return dark ? Color.FromArgb(52, 211, 153) : Color.FromArgb(4, 120, 87); } }
        public static Color SuccessSoft { get { return dark ? Color.FromArgb(16, 61, 49) : Color.FromArgb(236, 253, 245); } }
        public static Color NeutralSoft { get { return dark ? Color.FromArgb(30, 41, 59) : Color.FromArgb(241, 245, 249); } }

        public const string FontName = "Microsoft YaHei UI";

        public static Font Font(float size)
        {
            return new Font(FontName, size, FontStyle.Regular, GraphicsUnit.Point);
        }

        public static Font Font(float size, FontStyle style)
        {
            return new Font(FontName, size, style, GraphicsUnit.Point);
        }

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

        public static Color Blend(Color a, Color b, float amount)
        {
            if (amount < 0F) amount = 0F;
            if (amount > 1F) amount = 1F;
            int r = (int)(a.R + (b.R - a.R) * amount);
            int g = (int)(a.G + (b.G - a.G) * amount);
            int bl = (int)(a.B + (b.B - a.B) * amount);
            int al = (int)(a.A + (b.A - a.A) * amount);
            return Color.FromArgb(al, r, g, bl);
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
            if (d <= 0)
            {
                gp.AddRectangle(r);
                return gp;
            }
            gp.AddArc(r.X, r.Y, d, d, 180, 90);
            gp.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            gp.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            gp.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            gp.CloseFigure();
            return gp;
        }

        public static void FillRound(Graphics g, Rectangle r, int radius, Color color)
        {
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath gp = RoundRect(r, radius))
            using (SolidBrush b = new SolidBrush(color))
                g.FillPath(b, gp);
            g.SmoothingMode = old;
        }

        public static void DrawCard(Graphics g, Rectangle r, Color fill, Color border, int radius)
        {
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath gp = RoundRect(r, radius))
            {
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, gp);
                using (Pen p = new Pen(border, 1F)) g.DrawPath(p, gp);
            }
            g.SmoothingMode = old;
        }

        public static void DrawPill(Graphics g, Rectangle r, Color bg, Color fg, string text, Font font)
        {
            FillRound(g, r, PillRadius, bg);
            TextRenderer.DrawText(g, text, font, r, fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }

        public static Button FlatButton(string text)
        {
            UiButton b = new UiButton(text, UiButtonVariant.Secondary);
            b.Height = 32;
            return b;
        }

        public static Button SecondaryButton(string text)
        {
            UiButton b = new UiButton(text, UiButtonVariant.Secondary);
            b.Height = 32;
            return b;
        }

        public static Button PrimaryButton(string text)
        {
            UiButton b = new UiButton(text, UiButtonVariant.Primary);
            b.Height = 32;
            return b;
        }

        public static Button GhostButton(string text)
        {
            UiButton b = new UiButton(text, UiButtonVariant.Ghost);
            b.Height = 32;
            return b;
        }

        public static Button DangerButton(string text)
        {
            UiButton b = new UiButton(text, UiButtonVariant.Danger);
            b.Height = 32;
            return b;
        }

        public static void SetSelected(Button b, bool selected)
        {
            UiButton ub = b as UiButton;
            if (ub != null) { ub.Selected = selected; return; }
            if (b == null) return;
            b.BackColor = selected ? Accent : Surface;
            b.ForeColor = selected ? OnAccent : TextMain;
            b.Invalidate();
        }

        public static void StyleInput(Control c)
        {
            c.BackColor = InputBg;
            c.ForeColor = TextMain;
        }

        public static void EnableDoubleBuffer(Control c)
        {
            if (c == null) return;
            try
            {
                PropertyInfo pi = typeof(Control).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic);
                if (pi != null) pi.SetValue(c, true, null);
            }
            catch { }
        }

        public static void StyleCombo(ComboBox c)
        {
            c.FlatStyle = FlatStyle.Flat;
            c.BackColor = InputBg;
            c.ForeColor = TextMain;
        }
    }

    public class UiComboBox : ComboBox
    {
        bool hover;

        public UiComboBox()
        {
            DrawMode = DrawMode.OwnerDrawFixed;
            ItemHeight = 20;
            FlatStyle = FlatStyle.Flat;
            BackColor = Ui.InputBg;
            ForeColor = Ui.TextMain;
            Font = Ui.Font(9.5F);
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); UpdateRegion(); }
        protected override void OnResize(EventArgs e) { base.OnResize(e); UpdateRegion(); }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

        void UpdateRegion()
        {
            if (Width <= 0 || Height <= 0) return;
            using (GraphicsPath gp = Ui.RoundRect(new Rectangle(0, 0, Width, Height), 6))
            {
                Region old = Region;
                Region = new Region(gp);
                if (old != null) old.Dispose();
            }
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Bounds.Width <= 0 || e.Bounds.Height <= 0) return;
            Graphics g = e.Graphics;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            using (SolidBrush b = new SolidBrush(selected ? Ui.AccentSoft : Ui.InputBg))
                g.FillRectangle(b, e.Bounds);
            if (e.Index < 0 || e.Index >= Items.Count) return;
            Rectangle tr = new Rectangle(e.Bounds.X + 8, e.Bounds.Y, Math.Max(0, e.Bounds.Width - 12), e.Bounds.Height);
            TextRenderer.DrawText(g, GetItemText(Items[e.Index]), Font, tr, Ui.TextMain,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == 0x000F) PaintChrome();
        }

        void PaintChrome()
        {
            if (!IsHandleCreated || Width <= 0 || Height <= 0) return;
            using (Graphics g = Graphics.FromHwnd(Handle))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int arrowW = 22;
                Rectangle box = new Rectangle(0, 0, Width - 1, Height - 1);
                if (DropDownStyle == ComboBoxStyle.DropDownList)
                {
                    using (SolidBrush b = new SolidBrush(Ui.InputBg)) g.FillRectangle(b, ClientRectangle);
                }
                else
                {
                    using (SolidBrush b = new SolidBrush(Ui.InputBg))
                        g.FillRectangle(b, new Rectangle(Width - arrowW, 0, arrowW, Height));
                }
                using (GraphicsPath gp = Ui.RoundRect(box, 6))
                {
                    using (Pen p = new Pen(Focused ? Ui.Accent : (hover ? Ui.ControlBorderHover : Ui.ControlBorder), Focused ? 1.5F : 1F))
                        g.DrawPath(p, gp);
                }
                if (DropDownStyle == ComboBoxStyle.DropDownList)
                {
                    string text = (SelectedIndex >= 0 && SelectedIndex < Items.Count) ? GetItemText(Items[SelectedIndex]) : "";
                    Rectangle tr = new Rectangle(8, 0, Math.Max(0, Width - 8 - arrowW), Height);
                    TextRenderer.DrawText(g, text, Font, tr, Enabled ? Ui.TextMain : Ui.TextFaint,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
                int cx = Width - arrowW / 2 - 1;
                int cy = Height / 2;
                using (Pen p = new Pen(Focused ? Ui.TextMain : Ui.TextSub, 1.5F))
                {
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    p.LineJoin = LineJoin.Round;
                    g.DrawLines(p, new PointF[]
                    {
                        new PointF(cx - 4, cy - 2),
                        new PointF(cx, cy + 2),
                        new PointF(cx + 4, cy - 2)
                    });
                }
            }
        }
    }

    public class UiDatePicker : Control
    {
        DateTime value = DateTime.Today;
        CalendarPopup openPopup;
        int popupClosedAt;
        bool popupClosedOnce;

        public event EventHandler ValueChanged;

        public UiDatePicker()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
            TabStop = true;
            Font = Ui.Font(9.5F);
            Height = 30;
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;
        }

        public DateTime Value
        {
            get { return value; }
            set { SetValue(value.Date, true); }
        }

        void SetValue(DateTime d, bool raise)
        {
            d = d.Date;
            bool changed = d != value;
            value = d;
            Invalidate();
            if (changed && raise && ValueChanged != null) ValueChanged(this, EventArgs.Empty);
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color parentBg = (Parent != null && Parent.BackColor.A == 255) ? Parent.BackColor : Ui.Surface;
            using (SolidBrush pb = new SolidBrush(parentBg)) g.FillRectangle(pb, ClientRectangle);

            Rectangle box = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath gp = Ui.RoundRect(box, 8))
            {
                using (SolidBrush b = new SolidBrush(Ui.InputBg)) g.FillPath(b, gp);
                using (Pen p = new Pen(Focused ? Ui.Accent : Ui.Border, Focused ? 1.5F : 1F)) g.DrawPath(p, gp);
            }

            Rectangle tr = new Rectangle(12, 0, Math.Max(10, Width - 12 - 38), Height);
            TextRenderer.DrawText(g, value.ToString("yyyy-MM-dd"), Font, tr, Enabled ? Ui.TextMain : Ui.TextFaint,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            int gx = Width - 28;
            int gy = (Height - 15) / 2;
            Rectangle gr = new Rectangle(gx, gy, 15, 15);
            using (GraphicsPath gp = Ui.RoundRect(gr, 3))
            using (Pen p = new Pen(Ui.TextSub, 1.3F))
                g.DrawPath(p, gp);
            using (Pen p = new Pen(Ui.TextSub, 1.3F))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                g.DrawLine(p, gx + 3, gy + 5, gx + 12, gy + 5);
                g.DrawLine(p, gx + 5, gy - 1, gx + 5, gy + 2);
                g.DrawLine(p, gx + 10, gy - 1, gx + 10, gy + 2);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Focus();
            if (openPopup != null)
            {
                openPopup.ClosePopup();
                return;
            }
            if (popupClosedOnce && unchecked(Environment.TickCount - popupClosedAt) < 200) return;
            OpenPopup();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!Focused) return;
            SetValue(value.AddMonths(e.Delta > 0 ? -1 : 1), true);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Left || keyData == Keys.Right || keyData == Keys.Up || keyData == Keys.Down) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space || e.KeyCode == Keys.F4)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                if (openPopup != null) openPopup.ClosePopup(); else OpenPopup();
            }
            else if (e.KeyCode == Keys.Left) { e.Handled = true; e.SuppressKeyPress = true; SetValue(value.AddDays(-1), true); }
            else if (e.KeyCode == Keys.Right) { e.Handled = true; e.SuppressKeyPress = true; SetValue(value.AddDays(1), true); }
            else if (e.KeyCode == Keys.Up) { e.Handled = true; e.SuppressKeyPress = true; SetValue(value.AddDays(-7), true); }
            else if (e.KeyCode == Keys.Down) { e.Handled = true; e.SuppressKeyPress = true; SetValue(value.AddDays(7), true); }
            else if (e.KeyCode == Keys.PageUp) { e.Handled = true; e.SuppressKeyPress = true; SetValue(value.AddMonths(-1), true); }
            else if (e.KeyCode == Keys.PageDown) { e.Handled = true; e.SuppressKeyPress = true; SetValue(value.AddMonths(1), true); }
            else if (e.KeyCode == Keys.Escape && openPopup != null)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                openPopup.ClosePopup();
            }
        }

        void OpenPopup()
        {
            if (openPopup != null) return;
            CalendarPopup pop = new CalendarPopup(value, delegate(DateTime d) { SetValue(d, true); });
            pop.Closed += delegate
            {
                if (object.ReferenceEquals(openPopup, pop)) openPopup = null;
                popupClosedAt = Environment.TickCount;
                popupClosedOnce = true;
            };
            openPopup = pop;

            Point p = PointToScreen(new Point(0, Height + 4));
            Rectangle wa = Screen.FromControl(this).WorkingArea;
            int x = p.X;
            if (x + pop.Width > wa.Right) x = wa.Right - pop.Width;
            if (x < wa.Left) x = wa.Left;
            int y = p.Y;
            if (y + pop.Height > wa.Bottom) y = PointToScreen(new Point(0, 0)).Y - pop.Height - 4;
            if (y < wa.Top) y = wa.Top;
            pop.Location = new Point(x, y);
            pop.Show(FindForm());
        }

        class CalendarPopup : Form
        {
            const int Pad = 12;
            const int CellW = 32;
            const int CellH = 30;
            const int GridTop = 64;
            const int Rows = 6;

            static readonly string[] WeekNames = new string[] { "一", "二", "三", "四", "五", "六", "日" };

            DateTime viewMonth;
            DateTime selected;
            readonly Action<DateTime> onPick;
            readonly Font titleFont, dayFont, dayBoldFont, weekFont;
            readonly Rectangle prevRect, nextRect;
            int hoverCell = -1;
            int hoverNav;
            bool closing;

            public CalendarPopup(DateTime selected, Action<DateTime> onPick)
            {
                this.selected = selected.Date;
                viewMonth = new DateTime(this.selected.Year, this.selected.Month, 1);
                this.onPick = onPick;
                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                StartPosition = FormStartPosition.Manual;
                BackColor = Ui.Surface;
                ClientSize = new Size(Pad * 2 + CellW * 7, GridTop + CellH * Rows + 12);
                DoubleBuffered = true;
                KeyPreview = true;
                titleFont = Ui.Font(10F, FontStyle.Bold);
                dayFont = Ui.Font(9F);
                dayBoldFont = Ui.Font(9F, FontStyle.Bold);
                weekFont = Ui.Font(8F);
                prevRect = new Rectangle(Pad, 12, 24, 22);
                nextRect = new Rectangle(ClientSize.Width - Pad - 24, 12, 24, 22);
                MouseMove += OnPopupMouseMove;
                MouseLeave += delegate { hoverCell = -1; hoverNav = 0; Invalidate(); };
                MouseDown += OnPopupMouseDown;
                Resize += delegate
                {
                    if (Width <= 0 || Height <= 0) return;
                    using (GraphicsPath gp = Ui.RoundRect(new Rectangle(0, 0, Width, Height), 10))
                    {
                        Region old = Region;
                        Region = new Region(gp);
                        if (old != null) old.Dispose();
                    }
                };
            }

            public void ClosePopup()
            {
                if (closing) return;
                closing = true;
                Close();
            }

            protected override void OnDeactivate(EventArgs e)
            {
                base.OnDeactivate(e);
                if (!closing) ClosePopup();
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    titleFont.Dispose();
                    dayFont.Dispose();
                    dayBoldFont.Dispose();
                    weekFont.Dispose();
                }
                base.Dispose(disposing);
            }

            DateTime GridStart()
            {
                DateTime first = viewMonth;
                int offset = ((int)first.DayOfWeek + 6) % 7;
                return first.AddDays(-offset);
            }

            DateTime DateAt(int index)
            {
                return GridStart().AddDays(index);
            }

            int HitCell(Point p)
            {
                if (p.X < Pad || p.Y < GridTop) return -1;
                int col = (p.X - Pad) / CellW;
                int row = (p.Y - GridTop) / CellH;
                if (col < 0 || col >= 7 || row < 0 || row >= Rows) return -1;
                return row * 7 + col;
            }

            int HitNav(Point p)
            {
                if (prevRect.Contains(p)) return -1;
                if (nextRect.Contains(p)) return 1;
                return 0;
            }

            void OnPopupMouseMove(object sender, MouseEventArgs e)
            {
                int nav = HitNav(e.Location);
                int cell = nav == 0 ? HitCell(e.Location) : -1;
                if (nav != hoverNav || cell != hoverCell)
                {
                    hoverNav = nav;
                    hoverCell = cell;
                    Cursor = (nav != 0 || cell >= 0) ? Cursors.Hand : Cursors.Default;
                    Invalidate();
                }
            }

            void OnPopupMouseDown(object sender, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                int nav = HitNav(e.Location);
                if (nav != 0)
                {
                    viewMonth = viewMonth.AddMonths(nav);
                    hoverCell = -1;
                    Invalidate();
                    return;
                }
                int idx = HitCell(e.Location);
                if (idx >= 0) Pick(DateAt(idx));
            }

            void Pick(DateTime d)
            {
                selected = d.Date;
                if (onPick != null) onPick(selected);
                ClosePopup();
            }

            void MoveSelection(DateTime d)
            {
                selected = d.Date;
                viewMonth = new DateTime(selected.Year, selected.Month, 1);
                if (onPick != null) onPick(selected);
                hoverCell = -1;
                Invalidate();
            }

            protected override void OnKeyDown(KeyEventArgs e)
            {
                base.OnKeyDown(e);
                if (e.KeyCode == Keys.Escape || e.KeyCode == Keys.Enter)
                {
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    ClosePopup();
                }
                else if (e.KeyCode == Keys.Left) { e.Handled = true; e.SuppressKeyPress = true; MoveSelection(selected.AddDays(-1)); }
                else if (e.KeyCode == Keys.Right) { e.Handled = true; e.SuppressKeyPress = true; MoveSelection(selected.AddDays(1)); }
                else if (e.KeyCode == Keys.Up) { e.Handled = true; e.SuppressKeyPress = true; MoveSelection(selected.AddDays(-7)); }
                else if (e.KeyCode == Keys.Down) { e.Handled = true; e.SuppressKeyPress = true; MoveSelection(selected.AddDays(7)); }
                else if (e.KeyCode == Keys.PageUp) { e.Handled = true; e.SuppressKeyPress = true; MoveSelection(selected.AddMonths(-1)); }
                else if (e.KeyCode == Keys.PageDown) { e.Handled = true; e.SuppressKeyPress = true; MoveSelection(selected.AddMonths(1)); }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;

                using (GraphicsPath gp = Ui.RoundRect(new Rectangle(0, 0, Width - 1, Height - 1), 10))
                using (Pen p = new Pen(Ui.Border, 1F))
                    g.DrawPath(p, gp);

                DrawChevron(g, prevRect, false, hoverNav == -1);
                DrawChevron(g, nextRect, true, hoverNav == 1);

                Rectangle titleRect = new Rectangle(Pad + 28, 10, Width - (Pad + 28) * 2, 26);
                TextRenderer.DrawText(g, viewMonth.ToString("yyyy年M月"), titleFont, titleRect, Ui.TextMain,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                for (int c = 0; c < 7; c++)
                {
                    Rectangle wr = new Rectangle(Pad + c * CellW, 42, CellW, 18);
                    TextRenderer.DrawText(g, WeekNames[c], weekFont, wr, Ui.TextFaint,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                }

                DateTime start = GridStart();
                DateTime today = DateTime.Today;
                for (int i = 0; i < Rows * 7; i++)
                {
                    int row = i / 7;
                    int col = i % 7;
                    int cx = Pad + col * CellW + CellW / 2;
                    int cy = GridTop + row * CellH + CellH / 2;
                    Rectangle circle = new Rectangle(cx - 12, cy - 12, 24, 24);
                    DateTime date = start.AddDays(i);
                    bool isSelected = date == selected;
                    bool isToday = date == today;
                    bool inMonth = date.Month == viewMonth.Month && date.Year == viewMonth.Year;

                    if (isSelected)
                        Ui.FillRound(g, circle, 12, Ui.Accent);
                    else if (isToday)
                        Ui.FillRound(g, circle, 12, Ui.AccentSoft);
                    else if (i == hoverCell)
                        Ui.FillRound(g, circle, 12, Ui.HoverBg);

                    Color fg = isSelected ? Ui.OnAccent : (inMonth ? Ui.TextMain : Ui.TextFaint);
                    if (isToday && !isSelected) fg = Ui.Accent;
                    Font font = (isSelected || isToday) ? dayBoldFont : dayFont;
                    Rectangle dr = new Rectangle(cx - 14, cy - 12, 28, 24);
                    TextRenderer.DrawText(g, date.Day.ToString(), font, dr, fg,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                }
            }

            static void DrawChevron(Graphics g, Rectangle r, bool right, bool hover)
            {
                if (hover) Ui.FillRound(g, r, 6, Ui.HoverBg);
                int cx = r.X + r.Width / 2;
                int cy = r.Y + r.Height / 2;
                using (Pen p = new Pen(hover ? Ui.TextMain : Ui.TextSub, 1.6F))
                {
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    p.LineJoin = LineJoin.Round;
                    if (right)
                        g.DrawLines(p, new PointF[] { new PointF(cx - 3, cy - 4), new PointF(cx + 2, cy), new PointF(cx - 3, cy + 4) });
                    else
                        g.DrawLines(p, new PointF[] { new PointF(cx + 3, cy - 4), new PointF(cx - 2, cy), new PointF(cx + 3, cy + 4) });
                }
            }
        }
    }
}
