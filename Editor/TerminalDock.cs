using KekyNotepad.Services;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace KekyNotepad.Editor;

/// <summary>
/// Terminal area with tabs: each tab is its own shell, kept running while another tab is shown.
/// A strip on top lists them, with + to open another and × to close one.
/// </summary>
internal sealed class TerminalDock : Panel
{
    private readonly Panel _grip = new();
    private readonly TerminalTabStrip _strip = new();
    private readonly Panel _host = new();
    private readonly List<(TerminalControl Terminal, int Number)> _terminals = new();
    private TerminalControl _active = null!;
    private AppTheme _theme = AppTheme.Dark;
    private bool _usePowerShell;
    private float _fontSize = 12.5f;
    private string? _workingDirectory;
    private int _dragStart;
    private int _dragSize;

    public TerminalDock()
    {
        Dock = DockStyle.Bottom;
        Height = 220;
        Visible = false;

        _grip.Dock = DockStyle.Top;
        _grip.Height = 5;
        _grip.Cursor = Cursors.SizeNS;
        _grip.MouseDown += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                _dragStart = Cursor.Position.Y;
                _dragSize = Height;
            }
        };
        _grip.MouseMove += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                var limit = Parent is null ? 600 : Math.Max(100, Parent.ClientSize.Height - 140);
                Height = Math.Clamp(_dragSize - (Cursor.Position.Y - _dragStart), 80, limit);
            }
        };
        _grip.Paint += (_, e) =>
        {
            using var pen = new Pen(_theme.Border);
            e.Graphics.DrawLine(pen, 0, 0, _grip.Width, 0);
        };

        _strip.Dock = DockStyle.Top;
        _strip.TabSelected += (_, index) => Select(_terminals[index].Terminal);
        _strip.TabCloseRequested += (_, index) => CloseTerminal(_terminals[index].Terminal);
        _strip.NewTabRequested += (_, _) => AddTerminal(select: true);

        _host.Dock = DockStyle.Fill;

        Controls.Add(_host);
        Controls.Add(_strip);
        Controls.Add(_grip);
        _host.BringToFront();

        AddTerminal(select: true);
        Loc.Changed += (_, _) => RefreshStrip();
    }

    public AppTheme Theme
    {
        get => _theme;
        set
        {
            _theme = value;
            BackColor = value.EditorBack;
            _grip.BackColor = value.ToolBack;
            _strip.Theme = value;
            _host.BackColor = value.EditorBack;
            foreach (var (terminal, _) in _terminals)
            {
                terminal.Theme = value;
            }

            RefreshStrip();
            _grip.Invalidate();
        }
    }

    public bool ShowGrip
    {
        get => _grip.Visible;
        set => _grip.Visible = value;
    }

    public void FocusInput() => _active.FocusInput();

    public float FontSize
    {
        get => _fontSize;
        set
        {
            _fontSize = value;
            foreach (var (terminal, _) in _terminals)
            {
                terminal.FontSize = value;
            }
        }
    }

    /// <summary>Runs in the tab that is shown (logcat button).</summary>
    public void Execute(string command) => _active.Execute(command);

    public bool UsePowerShell
    {
        get => _usePowerShell;
        set
        {
            _usePowerShell = value;
            foreach (var (terminal, _) in _terminals)
            {
                terminal.UsePowerShell = value;
            }
        }
    }

    public void SetWorkingDirectory(string? directory)
    {
        _workingDirectory = directory;
        foreach (var (terminal, _) in _terminals)
        {
            terminal.SetWorkingDirectory(directory);
        }
    }

    public void Open()
    {
        Visible = true;
        _active.EnsureStarted();
    }

    public void Close() => Visible = false;

    public void Shutdown()
    {
        foreach (var (terminal, _) in _terminals)
        {
            terminal.Stop();
        }
    }

    private void AddTerminal(bool select)
    {
        var terminal = new TerminalControl
        {
            Dock = DockStyle.Fill,
            Theme = _theme,
            UsePowerShell = _usePowerShell,
            FontSize = _fontSize,
            Visible = false,
        };
        terminal.SetWorkingDirectory(_workingDirectory);
        // First free number, like "Untitled N" tabs: closing 2 of 1..3 makes the next one 2 again.
        var number = 1;
        while (_terminals.Exists(t => t.Number == number))
        {
            number++;
        }

        _terminals.Add((terminal, number));
        _host.Controls.Add(terminal);

        if (select)
        {
            Select(terminal);
        }
        else
        {
            RefreshStrip();
        }
    }

    private void Select(TerminalControl terminal)
    {
        _active = terminal;
        foreach (var (other, _) in _terminals)
        {
            other.Visible = ReferenceEquals(other, terminal);
        }

        if (Visible)
        {
            terminal.EnsureStarted();
            terminal.FocusInput();
        }

        RefreshStrip();
    }

    private void CloseTerminal(TerminalControl terminal)
    {
        // The last tab stays: closing it would only open an empty one again.
        if (_terminals.Count <= 1)
        {
            return;
        }

        var index = _terminals.FindIndex(t => ReferenceEquals(t.Terminal, terminal));
        _terminals.RemoveAt(index);
        _host.Controls.Remove(terminal);
        terminal.Dispose(); // stops its shell

        if (ReferenceEquals(_active, terminal))
        {
            Select(_terminals[Math.Min(index, _terminals.Count - 1)].Terminal);
        }
        else
        {
            RefreshStrip();
        }
    }

    private void RefreshStrip()
    {
        var titles = _terminals.ConvertAll(t => Loc.F("Terminal {0}", t.Number));
        _strip.SetTabs(titles, _terminals.FindIndex(t => ReferenceEquals(t.Terminal, _active)));
    }
}
