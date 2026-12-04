using KekyNotepad.Services;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace KekyNotepad.Editor;

/// <summary>
/// The terminal tabs, drawn exactly like the editor tabs in <see cref="TitleTabBar"/>: same height,
/// widths, rounded active tab with the accent line, hover pill, × and + buttons.
/// </summary>
internal sealed class TerminalTabStrip : Control
{
    private readonly List<string> _titles = new();
    private readonly List<Rectangle> _bounds = new();
    private readonly List<Rectangle> _closeBounds = new();
    private readonly ToolTip _toolTip = new() { ShowAlways = true };
    private Rectangle _addBounds;
    private AppTheme _theme = AppTheme.Dark;
    private int _selected;
    private int _hover = -1;
    private bool _hoverClose;
    private bool _hoverAdd;
    private string? _tip;

    public TerminalTabStrip()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.UserPaint,
            true);
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
        Height = Px(TitleTabBar.TabRowHeight);
    }

    public event EventHandler<int>? TabSelected;
    public event EventHandler<int>? TabCloseRequested;
    public event EventHandler? NewTabRequested;

    public AppTheme Theme
    {
        get => _theme;
        set
        {
            _theme = value;
            BackColor = value.ToolBack;
            Invalidate();
        }
    }

    public void SetTabs(IReadOnlyList<string> titles, int selected)
    {
        _titles.Clear();
        _titles.AddRange(titles);
        _selected = selected;
        _hover = -1;
        LayoutTabs();
        Invalidate();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        Height = Px(TitleTabBar.TabRowHeight);
        LayoutTabs();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutTabs();
    }

    private bool ShowClose(int index) => _titles.Count > 1 && (index == _selected || index == _hover);

    private void LayoutTabs()
    {
        _bounds.Clear();
        _closeBounds.Clear();
        var x = Px(10);
        var addSize = Px(30);
        var available = Math.Max(0, Width - x - addSize - Px(16));
        var widths = new List<int>();
        var total = 0;
        foreach (var title in _titles)
        {
            var measured = TextRenderer.MeasureText(title, Font, new Size(int.MaxValue, Height), TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            var width = Math.Clamp(measured.Width + Px(74), Px(130), Px(240));
            widths.Add(width);
            total += width;
        }

        if (_titles.Count > 0 && total > available)
        {
            // Same rule as the editor tabs: all shrink equally, down to a minimum.
            var each = Math.Max(Px(72), available / _titles.Count);
            for (var i = 0; i < widths.Count; i++)
            {
                widths[i] = each;
            }
        }

        foreach (var width in widths)
        {
            _bounds.Add(new Rectangle(x, 0, width, Height));
            _closeBounds.Add(new Rectangle(x + width - Px(9) - Px(20), ((Height - Px(20)) / 2) + Px(1), Px(20), Px(20)));
            x += width;
        }

        _addBounds = new Rectangle(x + Px(4), ((Height - addSize) / 2) + Px(1), addSize, addSize);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(_theme.ToolBack);

        for (var index = 0; index < _titles.Count; index++)
        {
            DrawTab(graphics, index);
        }

        if (_hoverAdd)
        {
            using var path = TitleTabBar.RoundedRectangle(Rectangle.Inflate(_addBounds, -Px(2), -Px(2)), Px(8));
            using var brush = new SolidBrush(_theme.TabHoverBack);
            graphics.FillPath(brush, path);
        }

        var cx = _addBounds.Left + (_addBounds.Width / 2f);
        var cy = _addBounds.Top + (_addBounds.Height / 2f);
        var half = Px(5);
        using (var pen = new Pen(_hoverAdd ? _theme.TabActiveFore : _theme.TabInactiveFore, Math.Max(1f, Px(1.3f))))
        {
            graphics.DrawLine(pen, cx - half, cy, cx + half, cy);
            graphics.DrawLine(pen, cx, cy - half, cx, cy + half);
        }
    }

    private void DrawTab(Graphics graphics, int index)
    {
        var bounds = _bounds[index];
        var active = index == _selected;
        var hovered = index == _hover;

        if (active)
        {
            var shape = new Rectangle(bounds.Left + Px(2), Px(4), bounds.Width - Px(4), Height - Px(4));
            using (var path = TitleTabBar.TopRoundedRectangle(shape, Px(9)))
            using (var brush = new SolidBrush(_theme.EditorBack))
            using (var outline = new Pen(_theme.Border))
            {
                graphics.FillPath(brush, path);
                graphics.DrawPath(outline, path);
            }

            using (var seam = new SolidBrush(_theme.EditorBack))
            {
                graphics.FillRectangle(seam, shape.Left + 1, Height - 1, shape.Width - 1, 2);
            }

            using var accent = new Pen(_theme.Accent, Math.Max(2f, Px(2f))) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            graphics.DrawLine(accent, shape.Left + Px(12), shape.Top + 1.5f, shape.Right - Px(12), shape.Top + 1.5f);
        }
        else if (hovered)
        {
            var pill = new Rectangle(bounds.Left + Px(3), Px(7), bounds.Width - Px(6), Height - Px(13));
            using var path = TitleTabBar.RoundedRectangle(pill, Px(7));
            using var brush = new SolidBrush(_theme.TabHoverBack);
            graphics.FillPath(brush, path);
        }
        else if (index + 1 != _selected)
        {
            using var separator = new Pen(_theme.Border);
            graphics.DrawLine(separator, bounds.Right - 1, Px(12), bounds.Right - 1, Height - Px(10));
        }

        var showClose = ShowClose(index);
        var foreground = active ? _theme.TabActiveFore : _theme.TabInactiveFore;
        var reserve = showClose ? Px(34) : Px(12);
        var textBounds = new Rectangle(bounds.Left + Px(14), Px(2), Math.Max(0, bounds.Width - Px(14) - reserve), Height - Px(2));
        var flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
        if (Loc.IsArabic)
        {
            flags |= TextFormatFlags.RightToLeft;
        }

        TextRenderer.DrawText(graphics, _titles[index], Font, textBounds, foreground, flags);

        if (!showClose)
        {
            return;
        }

        var close = _closeBounds[index];
        var closeHovered = hovered && _hoverClose;
        if (closeHovered)
        {
            using var hoverBrush = new SolidBrush(_theme.CloseHoverBack);
            graphics.FillEllipse(hoverBrush, close);
        }

        var x = close.Left + (close.Width / 2f);
        var y = close.Top + (close.Height / 2f);
        var h = Px(3);
        using var pen = new Pen(closeHovered ? Color.White : foreground, Math.Max(1f, Px(1.2f)));
        graphics.DrawLine(pen, x - h, y - h, x + h, y + h);
        graphics.DrawLine(pen, x + h, y - h, x - h, y + h);
    }

    private int HitTab(Point point) => _bounds.FindIndex(b => b.Contains(point));

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var hover = HitTab(e.Location);
        var hoverClose = hover >= 0 && _titles.Count > 1 && _closeBounds[hover].Contains(e.Location);
        var hoverAdd = _addBounds.Contains(e.Location);
        if (hover != _hover || hoverClose != _hoverClose || hoverAdd != _hoverAdd)
        {
            _hover = hover;
            _hoverClose = hoverClose;
            _hoverAdd = hoverAdd;
            Invalidate();
        }

        var tip = hoverClose ? Loc.T("Close terminal") : hoverAdd ? Loc.T("New terminal") : null;
        if (tip != _tip)
        {
            _tip = tip;
            _toolTip.SetToolTip(this, tip);
        }

        Cursor = hover >= 0 || hoverAdd ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = -1;
        _hoverClose = false;
        _hoverAdd = false;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_addBounds.Contains(e.Location) && e.Button == MouseButtons.Left)
        {
            NewTabRequested?.Invoke(this, EventArgs.Empty);
            return;
        }

        var index = HitTab(e.Location);
        if (index < 0)
        {
            return;
        }

        if (e.Button == MouseButtons.Middle || (e.Button == MouseButtons.Left && _titles.Count > 1 && _closeBounds[index].Contains(e.Location)))
        {
            TabCloseRequested?.Invoke(this, index);
        }
        else if (e.Button == MouseButtons.Left)
        {
            TabSelected?.Invoke(this, index);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _toolTip.Dispose();
        }

        base.Dispose(disposing);
    }

    private int Px(float value) => (int)Math.Round(value * DeviceDpi / 96.0);
}
