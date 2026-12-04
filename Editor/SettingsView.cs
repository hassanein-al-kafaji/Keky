using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using KekyNotepad.Services;

namespace KekyNotepad.Editor;

/// <summary>Everything the settings page shows; the form fills it in from its own state.</summary>
internal sealed class SettingsSnapshot
{
    public string Language { get; init; } = "en";
    public string ThemeKey { get; init; } = "dark";
    public string FontName { get; init; } = string.Empty;
    public float FontSize { get; init; }
    public int Direction { get; init; }
    public bool WordWrap { get; init; }
    public bool LineNumbers { get; init; }
    public string SyntaxName { get; init; } = string.Empty;
    public bool HasDocument { get; init; }
    public bool DeviceOpen { get; init; }
    public bool PowerShell { get; init; }
    public bool AutoSave { get; init; }
    public bool BoldText { get; init; }
    public bool CenterText { get; init; }
    public bool PhonesVisible { get; init; }
    public string? ScrcpyPath { get; init; }
}

/// <summary>
/// Settings page shown as a tab next to the documents: grouped cards, each row with a title,
/// a short description and its control. It owns no state: every change is reported through
/// <see cref="Command"/> and the form calls <see cref="Show"/> again.
/// </summary>
internal sealed class SettingsView : Panel
{
    private readonly FlowLayoutPanel _flow = new();
    private FlowLayoutPanel _cols = new();
    private FlowLayoutPanel _colA = new();
    private FlowLayoutPanel _colB = new();
    private readonly List<(Control Title, Control Card, int Col)> _sections = new();
    private readonly List<Action<int>> _sizers = new();
    private int _nextCol;
    private int _arrangedWidth = -1;
    private bool _arrangedTwoCol;
    private AppTheme _theme = AppTheme.Dark;
    private SettingsSnapshot _snapshot = new();
    private readonly List<Action<SettingsSnapshot>> _refreshers = new();
    private readonly List<TableLayoutPanel> _tables = new();
    private string? _builtKey;

    public SettingsView()
    {
        AutoScroll = true;
        Dock = DockStyle.Fill;
        Visible = false;
        DoubleBuffered = true;

        _flow.FlowDirection = FlowDirection.TopDown;
        _flow.WrapContents = false;
        _flow.AutoSize = true;
        _flow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _flow.Dock = DockStyle.None;
        Controls.Add(_flow);
        Resize += (_, _) =>
        {
            Arrange(false);
            CenterContent();
        };
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible && IsHandleCreated)
        {
            // The first layout can run before the panel has its final size: arrange again afterwards.
            BeginInvoke(new Action(() =>
            {
                Arrange(true);
                CenterContent();
            }));
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool ShowScrollBar(IntPtr hWnd, int bar, bool show);

    /// <summary>One column on narrow windows, two columns when the window is wide.</summary>
    private void Arrange(bool force)
    {
        if (_sections.Count == 0 || ClientSize.Width <= 0)
        {
            return;
        }

        var available = ClientSize.Width - Px(56);
        var gap = Px(24);
        var twoCol = available >= Px(1180);
        var width = twoCol
            ? Math.Min(Px(620), (available - gap) / 2)
            : Math.Clamp(available, Px(420), Px(860));

        if (!force && width == _arrangedWidth && twoCol == _arrangedTwoCol)
        {
            return;
        }

        _arrangedWidth = width;
        _arrangedTwoCol = twoCol;
        SuspendLayout();
        _cols.SuspendLayout();
        _colA.SuspendLayout();
        _colB.SuspendLayout();

        // Move the cards only when the column count changed: taking a control out of its parent and
        // adding it back re-creates every window inside it (seconds for this page in Arabic).
        var moved = false;
        foreach (var (_, card, col) in _sections)
        {
            moved |= card.Parent != (twoCol && col == 1 ? _colB : _colA);
        }

        // Hold every layout inside the cards until all windows exist and all widths are set:
        // otherwise each new window re-lays out its whole table (seconds on first open).
        foreach (var (_, card, _) in _sections)
        {
            HoldLayout(card, true);
        }

        int nextA = 0, nextB = 0;
        foreach (var (title, card, col) in _sections)
        {
            if (moved)
            {
                // Add straight to the new column (no Controls.Clear: that parks and re-creates them).
                var inB = twoCol && col == 1;
                var target = inB ? _colB : _colA;
                target.Controls.Add(title);
                target.Controls.Add(card);
                var index = inB ? nextB : nextA;
                target.Controls.SetChildIndex(title, index);
                target.Controls.SetChildIndex(card, index + 1);
                if (inB) nextB += 2; else nextA += 2;
            }

            card.MinimumSize = new Size(width, 0);
            card.MaximumSize = new Size(width, 0);
        }

        if (moved)
        {
            ShareFonts(_flow, new Dictionary<(string, float, FontStyle, GraphicsUnit), Font>());
        }

        _colB.Visible = twoCol;
        _colB.Margin = new Padding(twoCol ? gap : 0, 0, 0, 0);
        foreach (var sizer in _sizers)
        {
            sizer(width);
        }

        foreach (var (_, card, _) in _sections)
        {
            HoldLayout(card, false);
        }

        _colA.ResumeLayout(true);
        _colB.ResumeLayout(true);
        _cols.ResumeLayout(true);
        ResumeLayout(true);

        // Descriptions re-wrap when the card width changes: the cards are re-measured below at
        // their new width, then the page, so the scroll range matches the real content height.
        // Fix every card to its measured height (auto-size alone left the last row cut off).
        foreach (var (_, card, _) in _sections)
        {
            if (card.Controls.Count > 0 && card.Controls[0] is TableLayoutPanel table)
            {
                var inner = width - card.Padding.Horizontal;
                var height = table.GetPreferredSize(new Size(inner, 0)).Height;
                card.AutoSize = false;
                card.Size = new Size(width, height + card.Padding.Vertical);
            }

            card.PerformLayout();
        }

        _colA.PerformLayout();
        _colB.PerformLayout();
        _cols.PerformLayout();
        _flow.PerformLayout();
        AutoScrollMinSize = new Size(0, _flow.Height);
        if (IsHandleCreated)
        {
            ShowScrollBar(Handle, 0, false); // never a horizontal scrollbar: the content always fits
        }
    }

    /// <summary>
    /// On a monitor whose scale differs from the main one, WinForms gives every control its own
    /// scaled copy of its font. Text measuring caches fonts by instance, so ~90 copies made the
    /// layout take seconds: put back one shared instance per distinct font.
    /// </summary>
    private static void ShareFonts(Control control, Dictionary<(string, float, FontStyle, GraphicsUnit), Font> shared)
    {
        foreach (Control child in control.Controls)
        {
            var font = child.Font;
            var key = (font.Name, font.Size, font.Style, font.Unit);
            if (!shared.TryGetValue(key, out var instance))
            {
                shared[key] = font;
            }
            else if (!ReferenceEquals(instance, font))
            {
                child.Font = null; // an equal font is ignored by the setter: clear it first
                child.Font = instance;
            }

            ShareFonts(child, shared);
        }
    }

    /// <summary>Suspends a control and everything inside it, or resumes them innermost first.</summary>
    private static void HoldLayout(Control control, bool hold)
    {
        if (hold)
        {
            control.SuspendLayout();
        }

        foreach (Control child in control.Controls)
        {
            HoldLayout(child, hold);
        }

        if (!hold)
        {
            control.ResumeLayout(false); // the caller lays out once, from the top
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        NativeMethods.ApplyScrollBarTheme(Handle, _theme.IsDark);
    }

    // WS_EX_COMPOSITED: the page's ~140 child windows are painted into one buffer and shown
    // together, so a theme or language change never shows half-painted cards. Never send this
    // window WM_SETREDRAW (freeze the parent instead): together they left the page blank.
    protected override CreateParams CreateParams
    {
        get
        {
            var parameters = base.CreateParams;
            parameters.ExStyle |= 0x02000000;
            return parameters;
        }
    }

    /// <summary>(command name, value, the control that raised it).</summary>
    public event Action<string, int, Control>? Command;

    public AppTheme Theme
    {
        get => _theme;
        set
        {
            var old = _theme;
            _theme = value;
            if (IsHandleCreated)
            {
                NativeMethods.ApplyScrollBarTheme(Handle, _theme.IsDark);
            }

            // Re-creating the page took seconds: recolor the controls that are already there.
            if (!ReferenceEquals(old, value))
            {
                Recolor(this, old, value);
                Invalidate(true);
            }
        }
    }

    /// <summary>Shows the page with the given state (re-creates the controls).</summary>
    public void Show(SettingsSnapshot snapshot)
    {
        _snapshot = snapshot;
        if (_builtKey == KeyFor(snapshot))
        {
            // Same structure (language, theme, tabs): just move the values, no re-creation.
            foreach (var refresh in _refreshers)
            {
                refresh(snapshot);
            }
        }
        else
        {
            Rebuild();
        }
    }

    private string KeyFor(SettingsSnapshot snapshot) => $"{Loc.Language}|{snapshot.HasDocument}|{DeviceDpi}";

    /// <summary>
    /// Maps each color of the old theme to the same role in the new one. Within a theme the
    /// background roles differ from each other, and so do the text roles, so the mapping is exact.
    /// </summary>
    private static void Recolor(Control control, AppTheme from, AppTheme to)
    {
        Color Back(Color c) =>
            c == from.EditorBack ? to.EditorBack : c == from.ToolBack ? to.ToolBack : c == from.Border ? to.Border : c;
        Color Fore(Color c) =>
            c == from.TabActiveFore ? to.TabActiveFore : c == from.EditorFore ? to.EditorFore : c == from.DisabledFore ? to.DisabledFore : c;

        control.BackColor = Back(control.BackColor);
        control.ForeColor = Fore(control.ForeColor);
        switch (control)
        {
            case RoundButton button:
                button.Theme = to;
                break;
            case KeyChip chip:
                chip.Theme = to;
                break;
            case Button button:
                button.FlatAppearance.BorderColor = to.Border;
                button.FlatAppearance.MouseOverBackColor = to.MenuHover;
                button.FlatAppearance.MouseDownBackColor = to.TabHoverBack;
                break;
            case RoundedPanel panel:
                panel.Theme = to;
                break;
            case Segmented segmented:
                segmented.Theme = to;
                break;
            case RowText rowText:
                rowText.Theme = to;
                break;
        }

        foreach (Control child in control.Controls)
        {
            Recolor(child, from, to);
        }
    }

    private void CenterContent()
    {
        var left = Math.Max(0, (ClientSize.Width - _flow.Width) / 2);
        _flow.Location = new Point(left, _flow.Top);
    }

    private void Rebuild()
    {
        var scroll = -AutoScrollPosition.Y;
        _refreshers.Clear();
        _tables.Clear();
        _sections.Clear();
        _sizers.Clear();
        _arrangedWidth = -1;
        _builtKey = KeyFor(_snapshot);
        // Freeze painting while the page is re-created, then repaint once (no flicker). Freeze the
        // parent, never this panel: switching RightToLeft re-creates this panel's window (the new one
        // would paint the half-built page), and WM_SETREDRAW on a composited window left it blank.
        var frozenControl = Parent;
        var frozen = frozenControl is { IsHandleCreated: true } && Visible;
        if (frozen)
        {
            NativeMethods.SetRedraw(frozenControl!.Handle, false);
        }
        SuspendLayout();
        _flow.SuspendLayout();

        // Remove the old page first: flipping RightToLeft while it still exists would rebuild the
        // window handle of every old control (that was the multi-second pause on language change).
        // Dispose in place, layouts held: Controls.Clear would park every window (re-creating it) and
        // each removal would re-layout its table (together about two seconds).
        var oldControls = new Control[_flow.Controls.Count];
        _flow.Controls.CopyTo(oldControls, 0);
        foreach (var control in oldControls)
        {
            HoldLayout(control, true);
        }

        foreach (var control in oldControls)
        {
            control.Dispose();
        }

        RightToLeft = Loc.IsArabic ? RightToLeft.Yes : RightToLeft.No;
        BackColor = _theme.EditorBack;
        _flow.BackColor = _theme.EditorBack;
        _flow.RightToLeft = RightToLeft;
        _flow.Padding = new Padding(Px(8), Px(28), Px(8), Px(40));

        var s = _snapshot;

        _flow.Controls.Add(new Label
        {
            Text = Loc.T("Settings"),
            AutoSize = true,
            ForeColor = _theme.TabActiveFore,
            BackColor = _theme.EditorBack,
            Font = UiFonts.Get("Segoe UI Semibold", 20f),
            Margin = new Padding(Px(4), 0, 0, Px(4)),
        });

        _cols = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, WrapContents = false, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Margin = Padding.Empty, BackColor = _theme.EditorBack, RightToLeft = RightToLeft };
        _colA = NewColumn();
        _colB = NewColumn();
        _cols.Controls.Add(_colA);
        _cols.Controls.Add(_colB);
        _flow.Controls.Add(_cols);

        // ---- General
        _nextCol = 0;
        var general = Card(Loc.T("General"));
        Row(general, Loc.T("Interface language"), Loc.T("Language of menus, tooltips and dialogs."),
            Choice(new[] { "English", "العربية" }, x => x.Language == "ar" ? 1 : 0, value => Raise("language", value)));
        Row(general, Loc.T("Theme"), Loc.T("Color theme of the whole app."),
            Choice(new[] { Loc.T("Light"), Loc.T("Dark"), Loc.T("Black") }, x => Math.Max(0, Array.FindIndex(AppTheme.All, t => t.Key == x.ThemeKey)), value => Raise("theme", value)), last: true);

        // ---- Editor
        var editor = Card(Loc.T("Editor"));
        var fontDescription = Row(editor, Loc.T("Font"), $"{s.FontName}  ·  {s.FontSize:0.#} pt", ButtonControl(Loc.T("Change..."), "font"));
        _refreshers.Add(x => fontDescription.Description = $"{x.FontName}  ·  {x.FontSize:0.#} pt");
        Row(editor, Loc.T("Font size"), Loc.T("Also Ctrl++ and Ctrl+- anywhere in the editor."), SizeControl(s.FontSize));
        Row(editor, Loc.T("Text direction"), Loc.T("Automatic follows the text, or force one direction for every tab."),
            Choice(new[] { Loc.T("Auto"), Loc.T("Left to right"), Loc.T("Right to left") }, x => x.Direction, value => Raise("direction", value)));
        Row(editor, Loc.T("Bold text"), Loc.T("Thicker letters, easier to read."),
            Choice(new[] { Loc.T("Off"), Loc.T("On") }, x => x.BoldText ? 1 : 0, value => Raise("bold", value)));
        Row(editor, Loc.T("Center text"), Loc.T("Center every line instead of aligning it to one side."),
            Choice(new[] { Loc.T("Off"), Loc.T("On") }, x => x.CenterText ? 1 : 0, value => Raise("center", value)));
        Row(editor, Loc.T("Word wrap"), Loc.T("Wrap long lines inside the current tab."),
            Choice(new[] { Loc.T("Off"), Loc.T("On") }, x => x.WordWrap ? 1 : 0, value => Raise("wrap", value)));
        Row(editor, Loc.T("Line numbers"), Loc.T("Show a numbered column next to the text."),
            Choice(new[] { Loc.T("Off"), Loc.T("On") }, x => x.LineNumbers ? 1 : 0, value => Raise("numbers", value)), last: !s.HasDocument);
        if (s.HasDocument)
        {
            var syntaxButton = ButtonControl(s.SyntaxName + "   ▾", "syntax");
            Row(editor, Loc.T("Syntax language (this tab)"), Loc.T("Highlighting used for the current tab."), syntaxButton, last: true);
            _refreshers.Add(x => syntaxButton.Text = x.SyntaxName + "   ▾");
        }

        // ---- Device
        _nextCol = 1;
        var device = Card(Loc.T("Device and terminal"));
        Row(device, Loc.T("Phone screen"), Loc.T("Show the phone next to the terminal. Opening the tab keeps your choice."),
            Choice(new[] { Loc.T("Hidden"), Loc.T("Shown") }, x => x.PhonesVisible ? 1 : 0, value => Raise("phones", value)));
        Row(device, Loc.T("Terminal shell"), Loc.T("Shell used by the terminal in the Device tab."),
            Choice(new[] { "cmd", "PowerShell" }, x => x.PowerShell ? 1 : 0, value => Raise("shell", value)), last: true);

        // ---- Files
        _nextCol = 0;
        var files = Card(Loc.T("Files"));
        Row(files, Loc.T("Auto-save files"), Loc.T("Saves a changed file about a second after you stop typing."),
            Choice(new[] { Loc.T("Off"), Loc.T("On") }, x => x.AutoSave ? 1 : 0, value => Raise("autosave", value)));
        var buttons = new FlowLayoutPanel { AutoSize = true, WrapContents = true, BackColor = _theme.ToolBack, Margin = Padding.Empty };
        _sizers.Add(w => buttons.MaximumSize = new Size(w - Px(40), 0));
        buttons.Controls.Add(ButtonControl(Loc.T("New tab"), "new"));
        buttons.Controls.Add(ButtonControl(Loc.T("Open..."), "open"));
        buttons.Controls.Add(ButtonControl(Loc.T("Save"), "save"));
        buttons.Controls.Add(ButtonControl(Loc.T("Save As..."), "saveas"));
        buttons.Controls.Add(ButtonControl(Loc.T("Find..."), "find"));
        buttons.Controls.Add(ButtonControl(Loc.T("Close tab"), "close"));
        AddFull(files, buttons, last: true);

        // ---- Shortcuts
        _nextCol = 1;
        var shortcuts = Card(Loc.T("Keyboard shortcuts"));
        var items = new[]
        {
            "Ctrl+N|New tab", "Ctrl+O|Open", "Ctrl+S|Save", "Ctrl+Shift+S|Save As", "Ctrl+W|Close tab",
            "Ctrl+F|Find", "Ctrl+H|Find and replace", "Ctrl+,|Settings", "Ctrl+R|Text direction", "Ctrl++ / Ctrl+-|Font size", "Ctrl+0|Default text size",
            "Ctrl+D|Theme", "Ctrl+`|Device and terminal", "Ctrl+Shift+`|Show or hide the phone",
        };

        for (var i = 0; i < items.Length; i++)
        {
            var parts = items[i].Split('|');
            ShortcutRow(shortcuts, parts[0], Loc.T(parts[1]), i == items.Length - 1);
        }

        // ---- About
        _nextCol = 0;
        var about = Card(Loc.T("About"));
        var aboutPanel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            BackColor = _theme.ToolBack,
            Margin = Padding.Empty,
            Padding = new Padding(Px(8), Px(6), Px(8), Px(6)),
        };

        Label AboutLine(string text, string font, float size, Color color, int spaceAfter)
        {
            var label = new Label
            {
                Text = text,
                AutoSize = true,
                ForeColor = color,
                BackColor = _theme.ToolBack,
                Font = UiFonts.Get(font, size),
                Margin = new Padding(0, 0, 0, spaceAfter),
            };
            _sizers.Add(w => label.MaximumSize = new Size(Math.Max(Px(200), w - Px(72)), 0));
            return label;
        }

        aboutPanel.Controls.Add(AboutLine(Loc.T("Keky Notepad"), "Segoe UI Semibold", 17f, _theme.TabActiveFore, Px(2)));
        aboutPanel.Controls.Add(AboutLine(Loc.T("Version") + " " + Updater.Show(Updater.Current), "Segoe UI", 9.5f, _theme.DisabledFore, Px(14)));
        aboutPanel.Controls.Add(AboutLine(Loc.T("A code editor, a notepad and a phone screen mirror in one app, connected through a single cable."), "Segoe UI", 10.5f, _theme.EditorFore, Px(8)));
        aboutPanel.Controls.Add(AboutLine(Loc.T("Get the most out of your time and be more productive."), "Segoe UI Semibold", 10.5f, _theme.EditorFore, 0));
        AddFull(about, aboutPanel, last: true);

        foreach (var table in _tables)
        {
            table.ResumeLayout(false);
        }

        _flow.ResumeLayout(true);
        ResumeLayout(true);
        Arrange(true);
        CenterContent();
        AutoScrollPosition = new Point(0, scroll);

        if (frozen)
        {
            NativeMethods.SetRedraw(frozenControl!.Handle, true);
            frozenControl.Refresh();
        }
        else
        {
            Refresh();
        }
    }

    private void Raise(string name, int value) => Command?.Invoke(name, value, this);

    /// <summary>Creates a titled card and returns the table rows are added to.</summary>
    private TableLayoutPanel Card(string title)
    {
        var titleLabel = new Label
        {
            Text = title,
            AutoSize = true,
            ForeColor = _theme.DisabledFore,
            BackColor = _theme.EditorBack,
            Font = UiFonts.Get("Segoe UI Semibold", 10f),
            Margin = new Padding(Px(6), Px(20), 0, Px(8)),
        };

        var card = new RoundedPanel(_theme)
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0, 0, 0, 0),
            Padding = new Padding(3),
        };

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            BackColor = _theme.ToolBack,
            Margin = Padding.Empty,
        };
        table.SuspendLayout();
        _tables.Add(table);
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        card.Controls.Add(table);
        _sections.Add((titleLabel, card, _nextCol));
        return table;
    }

    private FlowLayoutPanel NewColumn() => new()
    {
        FlowDirection = FlowDirection.TopDown,
        WrapContents = false,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        Margin = Padding.Empty,
        BackColor = _theme.EditorBack,
        RightToLeft = RightToLeft,
    };

    private RowText Row(TableLayoutPanel table, string title, string description, Control control, bool last = false)
    {
        var text = new RowText(title, description, _theme)
        {
            BackColor = _theme.ToolBack,
            Font = UiFonts.Get("Segoe UI Semibold", 10.5f),
            Margin = Padding.Empty,
            Padding = new Padding(Px(16), Px(12), Px(8), Px(12)),
            Anchor = AnchorStyles.Left | AnchorStyles.Right,
            DescriptionWidth = Px(380),
        };
        _sizers.Add(w => text.DescriptionWidth = Math.Max(Px(200), (int)(w * 0.5)));

        control.Anchor = AnchorStyles.None;
        control.Margin = new Padding(Px(8), Px(10), Px(16), Px(10));

        var row = table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.Controls.Add(text, 0, row);
        table.Controls.Add(control, 1, row);
        if (!last)
        {
            Divider(table);
        }

        return text;
    }

    private void AddFull(TableLayoutPanel table, Control control, bool last)
    {
        control.Margin = new Padding(Px(12), Px(12), Px(12), Px(12));
        var row = table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.Controls.Add(control, 0, row);
        table.SetColumnSpan(control, 2);
        if (!last)
        {
            Divider(table);
        }
    }

    private void ShortcutRow(TableLayoutPanel table, string keys, string description, bool last)
    {
        var text = new Label
        {
            Text = description,
            AutoSize = true,
            ForeColor = _theme.EditorFore,
            BackColor = _theme.ToolBack,
            Font = UiFonts.Get("Segoe UI", 10f),
            Margin = new Padding(Px(16), Px(9), Px(8), Px(9)),
            Anchor = AnchorStyles.Left | AnchorStyles.Right,
        };

        var chip = new KeyChip(_theme)
        {
            Text = keys,
            AutoSize = true,
            ForeColor = _theme.EditorFore,
            BackColor = _theme.ToolBack,
            Font = UiFonts.Get("Segoe UI Semibold", 9f),
            Padding = new Padding(Px(8), Px(3), Px(8), Px(3)),
            Margin = new Padding(Px(8), Px(7), Px(16), Px(7)),
            Anchor = AnchorStyles.None,
            RightToLeft = RightToLeft.No,
        };

        var row = table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.Controls.Add(text, 0, row);
        table.Controls.Add(chip, 1, row);
        if (!last)
        {
            Divider(table);
        }
    }

    private void Divider(TableLayoutPanel table)
    {
        var line = new Panel { Height = 1, Dock = DockStyle.Fill, BackColor = _theme.Border, Margin = new Padding(Px(16), 0, Px(16), 0) };
        var row = table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 1));
        table.Controls.Add(line, 0, row);
        table.SetColumnSpan(line, 2);
    }

    private Control Choice(string[] options, Func<SettingsSnapshot, int> selected, Action<int> changed)
    {
        var control = new Segmented(options, selected(_snapshot), _theme) { Margin = Padding.Empty };
        control.SelectionChanged += changed;
        _refreshers.Add(x => control.SetSelected(selected(x)));
        return control;
    }

    private Control SizeControl(float size)
    {
        var panel = new FlowLayoutPanel { AutoSize = true, WrapContents = false, BackColor = _theme.ToolBack, Margin = Padding.Empty, FlowDirection = FlowDirection.LeftToRight, RightToLeft = RightToLeft.No };
        panel.Controls.Add(ButtonControl("−", "size-"));
        var sizeLabel = new Label
        {
            Text = $"{size:0.#}",
            Width = Px(48),
            Height = Px(32),
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = _theme.EditorFore,
            BackColor = _theme.ToolBack,
            Font = UiFonts.Get("Segoe UI Semibold", 10.5f),
            Margin = Padding.Empty,
        };
        panel.Controls.Add(sizeLabel);
        _refreshers.Add(x => sizeLabel.Text = $"{x.FontSize:0.#}");
        panel.Controls.Add(ButtonControl("+", "size+"));
        panel.Controls.Add(ButtonControl(Loc.T("Reset"), "size0"));
        return panel;
    }

    private Button ButtonControl(string text, string command)
    {
        var font = UiFonts.Get("Segoe UI", 10f);
        var button = new RoundButton(_theme)
        {
            Text = text,
            Font = font,
            Size = new Size(Math.Max(Px(34), TextRenderer.MeasureText(text, font).Width + Px(24)), Px(32)),
            Margin = new Padding(0, 0, Px(6), Px(4)),
        };
        button.Click += (_, _) =>
        {
            switch (command)
            {
                case "size-":
                    Command?.Invoke("size", -1, button);
                    break;
                case "size+":
                    Command?.Invoke("size", 1, button);
                    break;
                case "size0":
                    Command?.Invoke("size", 0, button);
                    break;
                default:
                    Command?.Invoke(command, 0, button);
                    break;
            }
        };
        return button;
    }

    private int Px(float value) => (int)Math.Round(value * DeviceDpi / 96.0);
}

/// <summary>
/// A row's title and its wrapped description, measured and drawn by one control. It replaces a
/// FlowLayoutPanel with two auto-size labels, which the card's table measured over and over
/// (most of the seconds a language change took).
/// </summary>
internal sealed class RowText : Control
{
    private const TextFormatFlags Base = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
    private string _description;
    private int _descriptionWidth = 300;
    private AppTheme _theme;
    private readonly Dictionary<int, (Size Title, List<string> Lines, Size Description)> _measured = new(); // by wrap width: the table asks for several
    private Font? _measuredFont;

    public RowText(string title, string description, AppTheme theme)
    {
        Text = title;
        _description = description;
        _theme = theme;
        AutoSize = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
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

    public string Description
    {
        get => _description;
        set
        {
            _description = value;
            Changed();
        }
    }

    /// <summary>The width the description wraps at.</summary>
    public int DescriptionWidth
    {
        get => _descriptionWidth;
        set
        {
            if (value != _descriptionWidth)
            {
                _descriptionWidth = value;
                Changed();
            }
        }
    }

    // The description font follows the title font, which WinForms scales for the monitor.
    private Font DescriptionFont => UiFonts.Get("Segoe UI", Font.SizeInPoints * 9f / 10.5f);

    private int Gap => (int)Math.Round(2 * DeviceDpi / 96.0);

    private TextFormatFlags Flags(TextFormatFlags flags) =>
        RightToLeft == RightToLeft.Yes ? flags | TextFormatFlags.Right | TextFormatFlags.RightToLeft : flags;

    private void Changed()
    {
        _measured.Clear();
        Parent?.PerformLayout(this, nameof(Text));
        Invalidate();
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        Changed();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        Changed();
    }

    protected override void OnRightToLeftChanged(EventArgs e)
    {
        base.OnRightToLeftChanged(e);
        Changed();
    }

    /// <summary>The description wraps at its set width, or narrower when the row has less room.</summary>
    private int WrapWidth(int available) =>
        Math.Max(1, available > 0 && available < int.MaxValue / 2 ? Math.Min(_descriptionWidth, available) : _descriptionWidth);

    private const TextFormatFlags Line = Base | TextFormatFlags.SingleLine;

    /// <summary>
    /// The title size, and the description split into lines that fit the width. Wrapped by hand:
    /// DrawText's word break splits Arabic words in the middle.
    /// </summary>
    private (Size Title, List<string> Lines, Size Description) Measure(int wrapWidth)
    {
        if (!ReferenceEquals(_measuredFont, Font))
        {
            _measured.Clear();
            _measuredFont = Font;
        }

        if (_measured.TryGetValue(wrapWidth, out var cached))
        {
            return cached;
        }

        var font = DescriptionFont;
        var lines = new List<string>();
        var widest = 0;
        var current = string.Empty;
        foreach (var word in _description.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = current.Length == 0 ? word : current + " " + word;
            var width = TextRenderer.MeasureText(candidate, font, Size.Empty, Flags(Line)).Width;
            if (current.Length > 0 && width > wrapWidth)
            {
                lines.Add(current);
                current = word;
            }
            else
            {
                current = candidate;
                widest = Math.Max(widest, width);
            }
        }

        if (current.Length > 0)
        {
            lines.Add(current);
            widest = Math.Max(widest, TextRenderer.MeasureText(current, font, Size.Empty, Flags(Line)).Width);
        }

        var lineHeight = TextRenderer.MeasureText("Ag", font, Size.Empty, Flags(Line)).Height;
        var title = TextRenderer.MeasureText(Text, Font, Size.Empty, Flags(Line));
        var result = (title, lines, new Size(widest, lines.Count * lineHeight));
        _measured[wrapWidth] = result;
        return result;
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var (title, _, description) = Measure(WrapWidth(proposedSize.Width - Padding.Horizontal));
        return new Size(
            Math.Max(title.Width, description.Width) + Padding.Horizontal,
            title.Height + Gap + description.Height + Padding.Vertical);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(BackColor);
        var rtl = RightToLeft == RightToLeft.Yes;
        // Padding.Left is the card's edge side, which is on the right in Arabic.
        var outer = Padding.Left;
        var inner = Padding.Right;
        var width = Math.Max(0, Width - outer - inner);
        var (title, lines, description) = Measure(WrapWidth(width));
        var left = rtl ? inner : outer;
        TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(left, Padding.Top, width, title.Height), _theme.EditorFore, Flags(Line));

        var font = DescriptionFont;
        var lineHeight = lines.Count == 0 ? 0 : description.Height / lines.Count;
        var y = Padding.Top + title.Height + Gap;
        foreach (var line in lines)
        {
            TextRenderer.DrawText(e.Graphics, line, font, new Rectangle(left, y, width, lineHeight), _theme.DisabledFore, Flags(Line));
            y += lineHeight;
        }
    }
}

/// <summary>Card container: rounded border and fill that follow the theme.</summary>
internal sealed class RoundedPanel : Panel
{
    private AppTheme _theme;

    public AppTheme Theme
    {
        get => _theme;
        set
        {
            _theme = value;
            Invalidate();
        }
    }

    public RoundedPanel(AppTheme theme)
    {
        _theme = theme;
        BackColor = theme.ToolBack;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(_theme.EditorBack);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = new GraphicsPath();
        var d = Math.Max(8, (int)Math.Round(10 * DeviceDpi / 96.0));
        path.AddArc(rect.Left, rect.Top, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Top, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.Left, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        using var fill = new SolidBrush(_theme.ToolBack);
        e.Graphics.FillPath(fill, path);
        using var pen = new Pen(_theme.Border);
        e.Graphics.DrawPath(pen, path);
    }
}

/// <summary>A row of mutually exclusive options drawn as one rounded control.</summary>
internal sealed class Segmented : Control
{
    private readonly string[] _options;
    private AppTheme _theme;

    public AppTheme Theme
    {
        get => _theme;
        set
        {
            _theme = value;
            Invalidate();
        }
    }
    private int _selected;
    private int _hover = -1;

    public Segmented(string[] options, int selected, AppTheme theme)
    {
        _options = options;
        _selected = selected;
        _theme = theme;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        Font = UiFonts.Get("Segoe UI", 10f);
        Cursor = Cursors.Hand;
        Size = new Size(MeasureWidth(), Px(30));
    }

    public event Action<int>? SelectionChanged;

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Size = new Size(MeasureWidth(), Px(30));
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        Size = new Size(MeasureWidth(), Px(30));
    }

    /// <summary>Changes the highlighted option without raising <see cref="SelectionChanged"/>.</summary>
    public void SetSelected(int index)
    {
        if (index != _selected)
        {
            _selected = index;
            Invalidate();
        }
    }

    private int SegmentWidth(int index) =>
        TextRenderer.MeasureText(_options[index], Font).Width + Px(26);

    private int MeasureWidth()
    {
        var total = 0;
        for (var i = 0; i < _options.Length; i++)
        {
            total += SegmentWidth(i);
        }

        return total + 2;
    }

    private int IndexAt(int x)
    {
        var left = 1;
        for (var i = 0; i < _options.Length; i++)
        {
            var width = SegmentWidth(i);
            if (x >= left && x < left + width)
            {
                return i;
            }

            left += width;
        }

        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var index = IndexAt(e.X);
        if (index != _hover)
        {
            _hover = index;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = -1;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        var index = IndexAt(e.X);
        if (e.Button == MouseButtons.Left && index >= 0 && index != _selected)
        {
            _selected = index;
            Invalidate();
            SelectionChanged?.Invoke(index);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(_theme.ToolBack);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var outer = new Rectangle(0, 0, Width - 1, Height - 1);
        using var outerPath = Round(outer, Px(7));
        using (var back = new SolidBrush(_theme.EditorBack))
        {
            g.FillPath(back, outerPath);
        }

        var left = 1;
        for (var i = 0; i < _options.Length; i++)
        {
            var width = SegmentWidth(i);
            var rect = new Rectangle(left, 1, width, Height - 3);
            if (i == _selected)
            {
                using var path = Round(Rectangle.Inflate(rect, -1, -1), Px(6));
                using var fill = new SolidBrush(_theme.Accent);
                g.FillPath(fill, path);
            }
            else if (i == _hover)
            {
                using var path = Round(Rectangle.Inflate(rect, -1, -1), Px(6));
                using var fill = new SolidBrush(_theme.MenuHover);
                g.FillPath(fill, path);
            }

            TextRenderer.DrawText(
                g,
                _options[i],
                Font,
                rect,
                i == _selected ? Color.White : _theme.EditorFore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            left += width;
        }

        using var border = new Pen(_theme.Border);
        g.DrawPath(border, outerPath);
    }

    private static GraphicsPath Round(Rectangle rect, int radius)
    {
        var path = new GraphicsPath();
        var d = radius * 2;
        path.AddArc(rect.Left, rect.Top, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Top, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.Left, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private int Px(float value) => (int)Math.Round(value * DeviceDpi / 96.0);
}

/// <summary>A keyboard shortcut drawn as a small rounded key cap.</summary>
internal sealed class KeyChip : Label
{
    private AppTheme _theme;

    public KeyChip(AppTheme theme)
    {
        _theme = theme;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    public AppTheme Theme
    {
        get => _theme;
        set { _theme = value; Invalidate(); }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var graphics = e.Graphics;
        graphics.Clear(Parent?.BackColor ?? _theme.ToolBack);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var radius = (int)Math.Round(6 * DeviceDpi / 96.0);
        using var path = ThemedMessageBox.Rounded(new Rectangle(0, 0, Width - 1, Height - 1), radius);
        using var fill = new SolidBrush(_theme.TabInactiveBack);
        graphics.FillPath(fill, path);
        TextRenderer.DrawText(graphics, Text, Font, ClientRectangle, _theme.TabActiveFore,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
    }
}
