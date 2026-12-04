using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace KekyNotepad.Editor;

/// <summary>
/// The app's one button: rounded, theme-coloured. Primary is filled with the accent, the rest are
/// quiet; a toggle stays filled while checked; ghost buttons only show a fill on hover (icons).
/// </summary>
internal sealed class RoundButton : Button
{
    private AppTheme _theme;
    private bool _hover;
    private bool _pressed;
    private bool _checked;

    public RoundButton(AppTheme theme, bool primary = false, bool destructive = false)
    {
        _theme = theme;
        Primary = primary;
        Destructive = destructive;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
    }

    public AppTheme Theme
    {
        get => _theme;
        set { _theme = value; Invalidate(); }
    }

    public bool Primary { get; set; }
    public bool Destructive { get; set; }
    public bool Ghost { get; set; }
    public bool IsToggle { get; set; }

    public bool Checked
    {
        get => _checked;
        set { _checked = value; Invalidate(); }
    }

    protected override void OnClick(EventArgs e)
    {
        if (IsToggle)
        {
            Checked = !Checked;
        }

        base.OnClick(e);
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _pressed = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Parent?.BackColor ?? _theme.ToolBack);

        var danger = _theme.IsDark ? Color.FromArgb(240, 110, 110) : Color.FromArgb(196, 43, 28);
        Color fill;
        Color text;
        if (Primary || _checked)
        {
            fill = _pressed ? ControlPaint.Dark(_theme.Accent, 0.1f) : _hover ? ControlPaint.Light(_theme.Accent, 0.2f) : _theme.Accent;
            text = Color.White;
        }
        else
        {
            fill = _pressed ? _theme.TabHoverBack : _hover ? _theme.MenuHover : Ghost ? Color.Empty : _theme.TabInactiveBack;
            text = Destructive ? danger : Enabled ? _theme.MenuFore : _theme.DisabledFore;
        }

        var radius = (int)Math.Round(Math.Min(8 * DeviceDpi / 96.0, Height / 2.0));
        using (var path = ThemedMessageBox.Rounded(new Rectangle(0, 0, Width - 1, Height - 1), radius))
        {
            if (!fill.IsEmpty)
            {
                using var brush = new SolidBrush(fill);
                graphics.FillPath(brush, path);
            }

            if (Focused && ShowFocusCues)
            {
                using var ring = new Pen(_theme.Accent, Math.Max(1f, DeviceDpi / 96f));
                graphics.DrawPath(ring, path);
            }
        }

        var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
        if (RightToLeft == RightToLeft.Yes)
        {
            flags |= TextFormatFlags.RightToLeft;
        }

        TextRenderer.DrawText(graphics, Text, Font, ClientRectangle, text, flags);
    }
}

/// <summary>A borderless text box inside a rounded frame that lights up with the accent on focus.</summary>
internal sealed class InputFrame : Panel
{
    private AppTheme _theme;

    public InputFrame(TextBox box, AppTheme theme)
    {
        Box = box;
        _theme = theme;
        box.BorderStyle = BorderStyle.None;
        Controls.Add(box);
        box.GotFocus += (_, _) => Invalidate();
        box.LostFocus += (_, _) => Invalidate();
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.IBeam;
        Theme = theme;
    }

    public TextBox Box { get; }

    public AppTheme Theme
    {
        get => _theme;
        set
        {
            _theme = value;
            Box.BackColor = value.EditorBack;
            Box.ForeColor = value.EditorFore;
            Invalidate();
        }
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        Box.Focus();
    }

    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        var inset = (int)Math.Round(10 * DeviceDpi / 96.0);
        Box.SetBounds(inset, Math.Max(0, (Height - Box.Height) / 2), Math.Max(1, Width - (inset * 2)), Box.Height);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Parent?.BackColor ?? _theme.ToolBack);
        var radius = (int)Math.Round(8 * DeviceDpi / 96.0);
        using var path = ThemedMessageBox.Rounded(new Rectangle(0, 0, Width - 1, Height - 1), radius);
        using var fill = new SolidBrush(_theme.EditorBack);
        graphics.FillPath(fill, path);
        using var pen = new Pen(Box.Focused ? _theme.Accent : _theme.Border, Math.Max(1f, DeviceDpi / 96f));
        graphics.DrawPath(pen, path);
    }
}
