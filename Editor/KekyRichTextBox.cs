using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace KekyNotepad.Editor;

/// <summary>
/// RichTextBox with two deliberate differences:
///  * no native right-click menu (the form copies / pastes on right-click instead);
///  * pasting is always plain text, so text copied from Word or a web page can
///    never bring in a foreign font and break the chosen editor font.
/// </summary>
internal sealed class KekyRichTextBox : RichTextBox
{
    private const int WM_CONTEXTMENU = 0x007B;
    private const int WM_PASTE = 0x0302;
    private const int WM_MOUSEWHEEL = 0x020A;

    private const int WM_SETCURSOR = 0x0020;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_KEYUP = 0x0101;
    private const int HTCLIENT = 1;

    public KekyRichTextBox()
    {
        Cursor = Cursors.IBeam;
    }

    protected override void WndProc(ref Message m)
    {
        // RichEdit flips between I-beam and arrow (over a selection, the left
        // margin, around line breaks). Keep the I-beam steady over the text area;
        // scroll bars keep their normal arrow.
        if (m.Msg == WM_SETCURSOR && (m.LParam.ToInt64() & 0xFFFF) == HTCLIENT)
        {
            Cursor.Current = Cursors.IBeam;
            m.Result = (IntPtr)1;
            return;
        }

        if (m.Msg == WM_MOUSEWHEEL && ZoomRequests.IsCtrlWheel(m.WParam))
        {
            ZoomRequests.Raise(ZoomRequests.DirectionOf(m.WParam));
            return;
        }

        // RichEdit flips the paragraph direction when Ctrl+Shift are released with no other key it
        // saw. Ctrl+Shift+T / Ctrl+Shift+S are taken by the form, so the editor never sees the letter
        // and the text jumped to the other side. Ctrl+Shift alone still switches, as in Notepad.
        if (m.Msg == WM_KEYDOWN && IsModifier(m.WParam) && (ModifierKeys & (Keys.Control | Keys.Shift)) != (Keys.Control | Keys.Shift))
        {
            s_shortcutChord = false;
        }

        if (m.Msg == WM_KEYUP && IsModifier(m.WParam) && s_shortcutChord)
        {
            if ((ModifierKeys & (Keys.Control | Keys.Shift)) == 0)
            {
                s_shortcutChord = false;
            }

            return;
        }

        if (m.Msg == WM_CONTEXTMENU)
        {
            return;
        }

        if (m.Msg == WM_PASTE)
        {
            PastePlainText();
            return;
        }

        base.WndProc(ref m);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        var key = keyData & Keys.KeyCode;
        if ((keyData & (Keys.Control | Keys.Shift)) == (Keys.Control | Keys.Shift) &&
            key is not (Keys.ShiftKey or Keys.ControlKey or Keys.Menu))
        {
            s_shortcutChord = true;
        }

        if (keyData == (Keys.Control | Keys.V) || keyData == (Keys.Shift | Keys.Insert))
        {
            PastePlainText();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    // Static: Ctrl+Shift+T opens a new editor, and that one receives the key-ups.
    private static bool s_shortcutChord;

    private static bool IsModifier(IntPtr wParam) => (Keys)(int)wParam is Keys.ShiftKey or Keys.ControlKey;

    public void PastePlainText()
    {
        if (ReadOnly)
        {
            return;
        }

        try
        {
            if (Clipboard.ContainsText(TextDataFormat.UnicodeText))
            {
                Paste(DataFormats.GetFormat(DataFormats.UnicodeText));
            }
        }
        catch (ExternalException)
        {
            // The clipboard is locked by another program; try again next time.
        }
    }
}
