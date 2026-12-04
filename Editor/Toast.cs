using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace KekyNotepad.Editor;

/// <summary>
/// A short message ("Copied!") shown as a rounded pill near the bottom middle of its parent,
/// then hidden again after a moment.
/// </summary>
internal sealed class Toast : Control
{
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 1400 };
    private AppTheme _theme = AppTheme.Dark;

    public Toast()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
        Visible = false;
        Font = UiFonts.Get("Segoe UI Semibold", 10f);
        _timer.Tick += (_, _) =>
        {
            _timer.Stop();
            Visible = false;
        };
    }

    public AppTheme Theme
    {
        get => _theme;
        set
        {
            _theme = value;
            Invalidate();
        }
    }

    public void ShowMessage(string text)
    {
        if (Parent is null)
        {
            return;
        }

        Text = text;
        var size = TextRenderer.MeasureText(text, Font);
        var width = size.Width + Px(36);
        var height = size.Height + Px(16);
        Bounds = new Rectangle(
            (Parent.ClientSize.Width - width) / 2,
            Parent.ClientSize.Height - height - Px(28),
            width,
            height);
        BringToFront();
        Visible = true;
        Invalidate();
        _timer.Stop();
        _timer.Start();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        // Corners take the editor colour, so the anti-aliased pill needs no jagged window region.
        e.Graphics.Clear(_theme.EditorBack);
        using (var path = Pill(new Rectangle(0, 0, Width - 1, Height - 1)))
        using (var brush = new SolidBrush(_theme.Accent))
        {
            e.Graphics.FillPath(brush, path);
        }

        TextRenderer.DrawText(
            e.Graphics,
            Text,
            Font,
            ClientRectangle,
            Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix |
            (Services.Loc.IsArabic ? TextFormatFlags.RightToLeft : 0));
    }

    private GraphicsPath Pill(Rectangle bounds)
    {
        var path = new GraphicsPath();
        var diameter = bounds.Height;
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 90, 180);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 180);
        path.CloseFigure();
        return path;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Dispose();
        }

        base.Dispose(disposing);
    }

    private int Px(float value) => (int)Math.Round(value * DeviceDpi / 96.0);
}
