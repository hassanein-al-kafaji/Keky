using System.Drawing;

namespace KekyNotepad.Editor;

/// <summary>
/// All colors used by the shell and the editor. A new instance is created only
/// for the two built-in themes, so switching themes is just a matter of swapping
/// this object and repainting.
/// </summary>
public sealed class AppTheme
{
    public required string Key { get; init; }
    public required bool IsDark { get; init; }

    public required Color Window { get; init; }
    public required Color MenuBack { get; init; }
    public required Color MenuFore { get; init; }
    public required Color MenuHover { get; init; }

    public required Color ToolBack { get; init; }
    public required Color ToolFore { get; init; }

    public required Color EditorBack { get; init; }
    public required Color EditorFore { get; init; }
    public required Color EditorSelection { get; init; }

    public required Color TabStripBack { get; init; }
    public required Color TabActiveBack { get; init; }
    public required Color TabInactiveBack { get; init; }
    public required Color TabHoverBack { get; init; }
    public required Color TabActiveFore { get; init; }
    public required Color TabInactiveFore { get; init; }
    public required Color CloseHoverBack { get; init; }

    public required Color StatusBack { get; init; }
    public required Color StatusFore { get; init; }

    public required Color Border { get; init; }
    public required Color Accent { get; init; }
    public required Color DisabledFore { get; init; }

    public required Color Keyword { get; init; }
    public required Color String { get; init; }
    public required Color Comment { get; init; }
    public required Color Number { get; init; }
    public required Color TypeName { get; init; }

    public static AppTheme Light { get; } = new()
    {
        Key = "light",
        IsDark = false,

        Window = Color.FromArgb(238, 238, 240),
        MenuBack = Color.FromArgb(252, 252, 252),
        MenuFore = Color.FromArgb(32, 32, 32),
        MenuHover = Color.FromArgb(236, 238, 242),

        ToolBack = Color.FromArgb(247, 247, 248),
        ToolFore = Color.FromArgb(32, 32, 36),

        EditorBack = Color.White,
        EditorFore = Color.FromArgb(30, 30, 30),
        EditorSelection = Color.FromArgb(173, 214, 255),

        TabStripBack = Color.FromArgb(238, 238, 240),
        TabActiveBack = Color.White,
        TabInactiveBack = Color.FromArgb(232, 232, 235),
        TabHoverBack = Color.FromArgb(226, 226, 230),
        TabActiveFore = Color.FromArgb(16, 16, 16),
        TabInactiveFore = Color.FromArgb(96, 96, 102),
        CloseHoverBack = Color.FromArgb(196, 43, 28),

        StatusBack = Color.FromArgb(238, 238, 240),
        StatusFore = Color.FromArgb(96, 96, 102),

        Border = Color.FromArgb(220, 220, 225),
        Accent = Color.FromArgb(0, 103, 192),
        DisabledFore = Color.FromArgb(140, 140, 146),

        Keyword = Color.FromArgb(0, 0, 255),
        String = Color.FromArgb(163, 21, 21),
        Comment = Color.FromArgb(0, 128, 0),
        Number = Color.FromArgb(9, 134, 88),
        TypeName = Color.FromArgb(38, 127, 153),
    };

    public static AppTheme Dark { get; } = new()
    {
        Key = "dark",
        IsDark = true,

        Window = Color.FromArgb(31, 31, 33),
        MenuBack = Color.FromArgb(40, 40, 43),
        MenuFore = Color.FromArgb(228, 228, 231),
        MenuHover = Color.FromArgb(56, 56, 61),

        ToolBack = Color.FromArgb(37, 37, 40),
        ToolFore = Color.FromArgb(222, 222, 226),

        EditorBack = Color.FromArgb(24, 24, 26),
        EditorFore = Color.FromArgb(214, 214, 218),
        EditorSelection = Color.FromArgb(38, 79, 120),

        TabStripBack = Color.FromArgb(31, 31, 33),
        TabActiveBack = Color.FromArgb(24, 24, 26),
        TabInactiveBack = Color.FromArgb(46, 46, 50),
        TabHoverBack = Color.FromArgb(50, 50, 55),
        TabActiveFore = Color.FromArgb(242, 242, 244),
        TabInactiveFore = Color.FromArgb(150, 150, 157),
        CloseHoverBack = Color.FromArgb(196, 43, 28),

        StatusBack = Color.FromArgb(31, 31, 33),
        StatusFore = Color.FromArgb(140, 140, 147),

        Border = Color.FromArgb(50, 50, 55),
        Accent = Color.FromArgb(76, 154, 255),
        DisabledFore = Color.FromArgb(118, 118, 125),

        Keyword = Color.FromArgb(86, 156, 214),
        String = Color.FromArgb(206, 145, 120),
        Comment = Color.FromArgb(106, 153, 85),
        Number = Color.FromArgb(181, 206, 168),
        TypeName = Color.FromArgb(78, 201, 176),
    };

    /// <summary>Pure black (OLED friendly): same text colors as the dark theme on #000.</summary>
    public static AppTheme Black { get; } = new()
    {
        Key = "black",
        IsDark = true,

        Window = Color.FromArgb(0, 0, 0),
        MenuBack = Color.FromArgb(18, 18, 18),
        MenuFore = Color.FromArgb(220, 220, 220),
        MenuHover = Color.FromArgb(34, 34, 34),

        ToolBack = Color.FromArgb(22, 22, 22),
        ToolFore = Color.FromArgb(220, 220, 220),

        EditorBack = Color.FromArgb(0, 0, 0),
        EditorFore = Color.FromArgb(224, 224, 224),
        EditorSelection = Color.FromArgb(38, 79, 120),

        TabStripBack = Color.FromArgb(10, 10, 10),
        TabActiveBack = Color.FromArgb(0, 0, 0),
        TabInactiveBack = Color.FromArgb(28, 28, 28),
        TabHoverBack = Color.FromArgb(40, 40, 40),
        TabActiveFore = Color.White,
        TabInactiveFore = Color.FromArgb(150, 150, 150),
        CloseHoverBack = Color.FromArgb(196, 43, 28),

        StatusBack = Color.FromArgb(10, 10, 10),
        StatusFore = Color.FromArgb(130, 130, 130),

        Border = Color.FromArgb(40, 40, 40),
        Accent = Color.FromArgb(76, 154, 255),
        DisabledFore = Color.FromArgb(105, 105, 105),

        Keyword = Color.FromArgb(86, 156, 214),
        String = Color.FromArgb(206, 145, 120),
        Comment = Color.FromArgb(106, 153, 85),
        Number = Color.FromArgb(181, 206, 168),
        TypeName = Color.FromArgb(78, 201, 176),
    };

    /// <summary>All themes, in the order the settings page lists them.</summary>
    public static AppTheme[] All => new[] { Light, Dark, Black };

    public static AppTheme FromKey(string? key)
    {
        foreach (var theme in All)
        {
            if (string.Equals(key, theme.Key, System.StringComparison.OrdinalIgnoreCase))
            {
                return theme;
            }
        }

        // Solarized was removed in 1.2: it was a dark theme, so keep those users on dark.
        return string.Equals(key, "solarized", System.StringComparison.OrdinalIgnoreCase) ? Dark : Light;
    }


    public static AppTheme Toggle(AppTheme theme) => theme.IsDark ? Light : Dark;
}
