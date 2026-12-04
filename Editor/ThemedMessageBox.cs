using KekyNotepad.Services;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace KekyNotepad.Editor;

/// <summary>
/// Message box drawn with the application theme: a rounded card with a soft shadow, an icon, the
/// question in bold with the details under it, and rounded buttons centred below. Mirrors itself for right-to-left languages.
/// </summary>
internal sealed class ThemedMessageBox : Form
{
    private const int CS_DROPSHADOW = 0x00020000;

    private readonly AppTheme _theme;
    private readonly MessageBoxIcon _icon;
    private readonly bool _rtl;
    private readonly Label _title;
    private readonly Label? _details;
    private readonly List<RoundButton> _buttonList = new();
    private Rectangle _iconBounds;
    private readonly int _textWidthDip;
    private DialogResult _escapeResult = DialogResult.Cancel;
    private Rectangle? _ownerBounds;

    private ThemedMessageBox(AppTheme theme, string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon, string[]? labels, bool noIsDestructive)
    {
        _theme = theme;
        _icon = icon;
        _rtl = Loc.IsArabic;

        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Text = caption;
        Font = new Font("Segoe UI", 10f, FontStyle.Regular, GraphicsUnit.Point);
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = theme.MenuBack;
        ForeColor = theme.EditorFore;
        KeyPreview = true;
        RightToLeft = _rtl ? RightToLeft.Yes : RightToLeft.No;

        var lines = text.Replace("\r", string.Empty).Split('\n', 2);
        var multiLine = lines.Length > 1 && !string.IsNullOrWhiteSpace(lines[1]);
        _textWidthDip = icon == MessageBoxIcon.None ? 420 : 380;

        _title = new Label
        {
            Text = multiLine ? lines[0] : text,
            AutoSize = true,
            UseMnemonic = false,
            ForeColor = theme.EditorFore,
            BackColor = Color.Transparent,
            Font = new Font("Segoe UI Semibold", 12f, FontStyle.Regular, GraphicsUnit.Point),
        };
        Controls.Add(_title);

        if (multiLine)
        {
            _details = new Label
            {
                Text = lines[1].TrimStart('\n'),
                AutoSize = true,
                UseMnemonic = false,
                ForeColor = theme.DisabledFore,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 10f, FontStyle.Regular, GraphicsUnit.Point),
            };
            Controls.Add(_details);
        }

        // Buttons are listed in reading order: first = the main action.
        switch (buttons)
        {
            case MessageBoxButtons.OK:
                AddButton(Label(labels, 0, "OK"), DialogResult.OK, primary: true, destructive: false);
                _escapeResult = DialogResult.OK;
                break;
            case MessageBoxButtons.YesNo:
                AddButton(Label(labels, 0, "Yes"), DialogResult.Yes, primary: true, destructive: false);
                AddButton(Label(labels, 1, "No"), DialogResult.No, primary: false, destructive: noIsDestructive);
                _escapeResult = DialogResult.No;
                break;
            case MessageBoxButtons.OKCancel:
                AddButton(Label(labels, 0, "OK"), DialogResult.OK, primary: true, destructive: false);
                AddButton(Label(labels, 1, "Cancel"), DialogResult.Cancel, primary: false, destructive: false);
                break;
            default: // YesNoCancel
                AddButton(Label(labels, 0, "Yes"), DialogResult.Yes, primary: true, destructive: false);
                AddButton(Label(labels, 1, "No"), DialogResult.No, primary: false, destructive: noIsDestructive);
                AddButton(Label(labels, 2, "Cancel"), DialogResult.Cancel, primary: false, destructive: false);
                break;
        }

        LayoutCard();
    }

    public static DialogResult Show(
        IWin32Window? owner,
        AppTheme theme,
        string text,
        string caption,
        MessageBoxButtons buttons = MessageBoxButtons.OK,
        MessageBoxIcon icon = MessageBoxIcon.None,
        string[]? labels = null,
        bool noIsDestructive = false)
    {
        using var box = new ThemedMessageBox(theme, text, caption, buttons, icon, labels, noIsDestructive);
        box._ownerBounds = (owner as Control)?.FindForm()?.Bounds;
        return box.ShowDialog(owner);
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var parameters = base.CreateParams;
            parameters.ClassStyle |= CS_DROPSHADOW;
            return parameters;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        NativeMethods.TryUseRoundedCorners(Handle);
        LayoutCard();
    }

    // Windows can still grow the window while loading it (empty space under the buttons): measure once more
    // just before it shows, then center with the final size.
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        LayoutCard();
        CenterOnOwner();
    }

    // Everything is measured in the monitor's pixels: on a monitor with other scaling, lay out again
    // (Windows rescales the fonts, the painted shapes and sizes follow from here).
    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        LayoutCard();
        // Moving inside WM_DPICHANGED starts another change: center once this one is done.
        BeginInvoke(new Action(CenterOnOwner));
        Invalidate(true);
    }

    // CenterParent measured the size on the primary monitor's DPI: center again with the real size.
    private void CenterOnOwner()
    {
        if (_ownerBounds is not { } area)
        {
            return;
        }

        Location = new Point(area.Left + ((area.Width - Width) / 2), area.Top + ((area.Height - Height) / 2));
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
        {
            DialogResult = _escapeResult;
            e.Handled = true;
        }

        base.OnKeyDown(e);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);

        // Rounded card on every Windows version (Windows 11 also rounds it itself).
        using var path = Rounded(new Rectangle(0, 0, Width, Height), Px(12));
        Region = new Region(path);
    }

    private void LayoutCard()
    {
        var textWidth = Px(_textWidthDip);
        _title.MaximumSize = new Size(textWidth, 0);
        if (_details is not null)
        {
            _details.MaximumSize = new Size(textWidth, 0);
        }

        var pad = Px(26);
        var iconSize = _icon == MessageBoxIcon.None ? 0 : Px(40);
        var iconGap = _icon == MessageBoxIcon.None ? 0 : Px(16);

        var textHeight = _title.PreferredSize.Height + (_details is null ? 0 : Px(6) + _details.PreferredSize.Height);
        var contentWidth = Math.Max(_title.PreferredSize.Width, _details?.PreferredSize.Width ?? 0);
        var buttonHeight = Px(36);
        var buttonGap = Px(8);
        var buttonsWidth = 0;
        foreach (var button in _buttonList)
        {
            button.Size = new Size(Math.Max(Px(96), TextRenderer.MeasureText(button.Text, button.Font).Width + Px(32)), buttonHeight);
            buttonsWidth += button.Width;
        }

        buttonsWidth += Math.Max(0, _buttonList.Count - 1) * buttonGap;

        var width = Math.Max(Px(380), Math.Max(pad * 2 + iconSize + iconGap + contentWidth, pad * 2 + buttonsWidth));
        var headerHeight = Math.Max(iconSize, textHeight);
        var buttonsTop = pad + headerHeight + Px(24);
        var height = buttonsTop + buttonHeight + pad;
        ClientSize = new Size(width, height);

        // Icon on the leading side, text next to it (mirrored in Arabic).
        var iconLeft = _rtl ? width - pad - iconSize : pad;
        _iconBounds = new Rectangle(iconLeft, pad + Math.Max(0, (Math.Min(textHeight, Px(56)) - iconSize) / 2), iconSize, iconSize);
        var textStart = pad + iconSize + iconGap;
        var top = pad + Math.Max(0, (iconSize - textHeight) / 2);
        Place(_title, top, textStart);
        if (_details is not null)
        {
            Place(_details, top + _title.PreferredSize.Height + Px(6), textStart);
        }

        // Buttons centred under the text, main action first in reading order (mirrored in Arabic).
        var x = _rtl ? (width + buttonsWidth) / 2 : (width - buttonsWidth) / 2;
        foreach (var button in _buttonList)
        {
            if (_rtl)
            {
                x -= button.Width;
                button.Location = new Point(x, buttonsTop);
                x -= buttonGap;
            }
            else
            {
                button.Location = new Point(x, buttonsTop);
                x += button.Width + buttonGap;
            }
        }

        // Reading order for Tab: main action first.
        for (var i = 0; i < _buttonList.Count; i++)
        {
            _buttonList[i].TabIndex = i;
        }
    }

    private void Place(Label label, int top, int start)
    {
        var size = label.PreferredSize;
        label.Location = new Point(_rtl ? ClientSize.Width - start - size.Width : start, top);
    }

    private static string Label(string[]? labels, int index, string fallback) =>
        labels is not null && index < labels.Length ? labels[index] : Loc.T(fallback);

    private void AddButton(string caption, DialogResult result, bool primary, bool destructive)
    {
        var button = new RoundButton(_theme, primary, destructive)
        {
            Text = caption,
            DialogResult = result,
            Font = new Font(primary ? "Segoe UI Semibold" : "Segoe UI", 10f, FontStyle.Regular, GraphicsUnit.Point),
            RightToLeft = RightToLeft,
        };
        Controls.Add(button);
        _buttonList.Add(button);

        if (primary)
        {
            AcceptButton = button;
            ActiveControl = button;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        // Hairline outline just inside the rounded edge, so the card stands out on any background.
        using (var path = Rounded(new Rectangle(0, 0, Width - 1, Height - 1), Px(12)))
        using (var pen = new Pen(_theme.Border))
        {
            graphics.DrawPath(pen, path);
        }

        if (_icon != MessageBoxIcon.None)
        {
            DrawIcon(graphics);
        }

    }

    private void DrawIcon(Graphics graphics)
    {
        var (glyph, color) = _icon switch
        {
            // Segoe MDL2 Assets glyphs: the same line icons Windows 10/11 use.
            MessageBoxIcon.Error => ("", Color.FromArgb(232, 80, 80)),
            MessageBoxIcon.Warning => ("", _theme.IsDark ? Color.FromArgb(252, 196, 70) : Color.FromArgb(200, 130, 0)),
            MessageBoxIcon.Information => ("", _theme.Accent),
            _ => ("", _theme.Accent),
        };

        // A soft tinted disc with the glyph in the accent colour.
        using (var brush = new SolidBrush(Color.FromArgb(_theme.IsDark ? 48 : 32, color)))
        {
            graphics.FillEllipse(brush, _iconBounds);
        }

        using var font = new Font("Segoe MDL2 Assets", 15f, FontStyle.Regular, GraphicsUnit.Point);
        TextRenderer.DrawText(
            graphics,
            glyph,
            font,
            _iconBounds,
            color,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    internal static GraphicsPath Rounded(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        var d = Math.Max(1, radius * 2);
        path.AddArc(bounds.Left, bounds.Top, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Top, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private int Px(int value) => (int)Math.Round(value * DeviceDpi / 96.0);
}
