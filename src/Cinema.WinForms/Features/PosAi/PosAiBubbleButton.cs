using System.Drawing.Drawing2D;

namespace Cinema.WinForms.Features.PosAi;

internal sealed class PosAiBubbleButton : Control
{
    private static readonly Color BgNormal = ColorTranslator.FromHtml("#2563EB");
    private static readonly Color BgHover = ColorTranslator.FromHtml("#1D4ED8");
    private static readonly Color BgOpen = ColorTranslator.FromHtml("#1E293B");
    private static readonly Color RingColor = ColorTranslator.FromHtml("#BFDBFE");

    private bool hovered;
    private bool isOpen;

    internal PosAiBubbleButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        Size = new Size(56, 56);
        Cursor = Cursors.Hand;
        AccessibleName = "Mở trợ lý Bé Bắp POS (F9)";
        TabStop = false;
    }

    internal void SetOpen(bool open)
    {
        if (isOpen == open) return;
        isOpen = open;
        Invalidate();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        using var path = new GraphicsPath();
        path.AddEllipse(0, 0, Width - 1, Height - 1);
        Region = new Region(path);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        hovered = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hovered = false;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        var rect = new Rectangle(2, 2, Width - 5, Height - 5);
        Color fill = isOpen ? BgOpen : hovered ? BgHover : BgNormal;

        using (var brush = new SolidBrush(fill))
            g.FillEllipse(brush, rect);

        using (var pen = new Pen(RingColor, 2f))
            g.DrawEllipse(pen, rect);

        string glyph = isOpen ? "✕" : "🍿";
        using var font = new Font("Segoe UI Emoji", isOpen ? 14f : 19f, isOpen ? FontStyle.Bold : FontStyle.Regular);
        TextRenderer.DrawText(
            g,
            glyph,
            font,
            new Rectangle(0, 0, Width, Height),
            Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}
