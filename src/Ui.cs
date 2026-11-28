// Small custom controls so the WinForms window looks modern (dark, rounded, toggle switches).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace NaTrainer
{
    public static class Theme
    {
        public static readonly Color Bg = ColorTranslator.FromHtml("#0f1512"), Card = ColorTranslator.FromHtml("#171f1b"),
            Line = ColorTranslator.FromHtml("#2b3731"), Text = ColorTranslator.FromHtml("#e6ece8"), Muted = ColorTranslator.FromHtml("#93a49a"),
            Accent = ColorTranslator.FromHtml("#ff8a3d"), Good = ColorTranslator.FromHtml("#5fd07a"), Bad = ColorTranslator.FromHtml("#e5484d");

        public static GraphicsPath Round(Rectangle r, int rad)
        {
            var p = new GraphicsPath(); int d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }
    }

    public class CardPanel : Panel
    {
        public string Title = "";
        public CardPanel() { DoubleBuffered = true; BackColor = Theme.Bg; }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = Theme.Round(r, 10))
            using (var b = new SolidBrush(Theme.Card)) using (var pen = new Pen(Theme.Line))
            { e.Graphics.FillPath(b, path); e.Graphics.DrawPath(pen, path); }
            using (var f = new Font("Segoe UI Semibold", 10f)) using (var b = new SolidBrush(Theme.Text))
                e.Graphics.DrawString(Title, f, b, 14, 10);
        }
    }

    public class ToggleSwitch : Control
    {
        bool on; public event EventHandler CheckedChanged;
        public ToggleSwitch() { Size = new Size(42, 22); DoubleBuffered = true; Cursor = Cursors.Hand; }
        public bool Checked { get { return on; } set { if (on != value) { on = value; Invalidate(); if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty); } } }
        protected override void OnClick(EventArgs e) { Checked = !on; base.OnClick(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; e.Graphics.Clear(Parent != null ? Parent.BackColor : Theme.Card);
            using (var path = Theme.Round(new Rectangle(0, 0, Width - 1, Height - 1), Height / 2))
            using (var b = new SolidBrush(on ? Theme.Accent : Theme.Line)) e.Graphics.FillPath(b, path);
            int d = Height - 6, x = on ? Width - d - 3 : 3;
            using (var b = new SolidBrush(Color.White)) e.Graphics.FillEllipse(b, x, 3, d, d);
        }
    }

    public class FlatButton : Control
    {
        public bool Primary; bool hover, down;
        public FlatButton() { DoubleBuffered = true; Cursor = Cursors.Hand; Font = new Font("Segoe UI", 9.5f); Height = 32; SetStyle(ControlStyles.Selectable, true); }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) OnClick(EventArgs.Empty); base.OnKeyDown(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Card);
            Color bg, fg, bd;
            if (!Enabled) { bg = Theme.Card; fg = Theme.Muted; bd = Theme.Line; }
            else if (Primary) { bg = down ? Color.FromArgb(214, 108, 40) : hover ? Color.FromArgb(255, 160, 90) : Theme.Accent; fg = Color.FromArgb(26, 18, 9); bd = bg; }
            else { bg = down ? Theme.Line : hover ? Color.FromArgb(36, 48, 42) : Theme.Bg; fg = Theme.Text; bd = hover ? Theme.Muted : Theme.Line; }
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var p = Theme.Round(r, 7)) using (var b = new SolidBrush(bg)) using (var pen = new Pen(bd)) { g.FillPath(b, p); g.DrawPath(pen, p); }
            TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Width, Height), fg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }
}
