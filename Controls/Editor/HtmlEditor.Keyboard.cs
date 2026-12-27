using System;
using System.Text;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.VisualTree;
using Std.Html.Editing.Carets;
using Std.Html.Editing.Commands;
using Std.Html.Editing.Paragraphs;

namespace Std.Html.Controls.Editor;

// The keys of the editor. They are the same as in a text box of Avalonia,
// together with the usual shortcuts of mail programs.
public sealed partial class HtmlEditor
{
    /// <summary>Adds the text that the user types.</summary>
    /// <param name="e">The text.</param>
    protected override void OnTextInput(TextInputEventArgs e)
    {
        base.OnTextInput(e);
        if (e.Handled || _editor is null || RemoveControlCharacters(e.Text) is not { Length: > 0 } text)
        {
            return;
        }

        ReportTyping();
        Run(editor =>
        {
            editor.RemoveComposition();
            editor.Type(text);
            return true;
        });
        ReportTypedText(text);
        e.Handled = true;
    }

    private protected override bool ActivatesLinks(KeyModifiers modifiers)
    {
        return this.GetPlatformSettings()?.HotkeyConfiguration is { } shortcuts && modifiers == shortcuts.CommandModifiers;
    }

    private protected override bool ProcessKey(KeyEventArgs e)
    {
        // The input method uses all keys while the user composes a text.
        if (_editor is null or { HasComposition: true } || this.GetPlatformSettings()?.HotkeyConfiguration is not { } shortcuts)
        {
            return false;
        }

        if (e.Key is Key.Escape && _handle is not null)
        {
            StopResizing();
            return true;
        }

        return base.ProcessKey(e)
            || ProcessClipboardKey(shortcuts, e)
            || ProcessHistoryKey(shortcuts, e)
            || ProcessFormatKey(shortcuts, e)
            || ProcessCaretKey(shortcuts, e)
            || ProcessEditKey(shortcuts, e);
    }

    private static string RemoveControlCharacters(string? text)
    {
        var result = new StringBuilder();
        foreach (var character in text ?? "")
        {
            if (!char.IsControl(character))
            {
                result.Append(character);
            }
        }

        return result.ToString();
    }

    private bool ProcessClipboardKey(PlatformHotkeyConfiguration shortcuts, KeyEventArgs e)
    {
        if (Matches(shortcuts.Cut, e))
        {
            _ = Cut();
            return true;
        }

        if (e.Key is Key.V && e.KeyModifiers == (shortcuts.CommandModifiers | KeyModifiers.Shift))
        {
            _ = PasteAsPlainText();
            return true;
        }

        if (Matches(shortcuts.Paste, e))
        {
            _ = Paste();
            return true;
        }

        return false;
    }

    private bool ProcessHistoryKey(PlatformHotkeyConfiguration shortcuts, KeyEventArgs e)
    {
        if (Matches(shortcuts.Undo, e))
        {
            Execute(EditCommands.Undo);
            return true;
        }

        if (Matches(shortcuts.Redo, e))
        {
            Execute(EditCommands.Redo);
            return true;
        }

        return false;
    }

    private bool ProcessCaretKey(PlatformHotkeyConfiguration shortcuts, KeyEventArgs e)
    {
        if (FindMovement(shortcuts, e, out var extendsSelection) is not { } movement)
        {
            return false;
        }

        MoveCaret(movement, extendsSelection);
        return true;
    }

    private bool ProcessFormatKey(PlatformHotkeyConfiguration shortcuts, KeyEventArgs e)
    {
        var isCommand = e.KeyModifiers == shortcuts.CommandModifiers;
        var isShiftedCommand = e.KeyModifiers == (shortcuts.CommandModifiers | KeyModifiers.Shift);
        var command = e.Key switch
        {
            Key.B when isCommand => EditCommands.ToggleBold,
            Key.I when isCommand => EditCommands.ToggleItalic,
            Key.U when isCommand => EditCommands.ToggleUnderline,
            Key.OemOpenBrackets when isCommand => EditCommands.Outdent,
            Key.OemCloseBrackets when isCommand => EditCommands.Indent,
            Key.OemPipe or Key.OemBackslash when isCommand => EditCommands.ClearFormat,
            Key.D5 when isShiftedCommand => EditCommands.ToggleStrikeThrough,
            Key.D7 when isShiftedCommand => EditCommands.ToggleNumberedList,
            Key.D8 when isShiftedCommand => EditCommands.ToggleBulletedList,
            Key.D9 when isShiftedCommand => EditCommands.ToggleQuote,
            Key.L when isShiftedCommand => EditCommands.SetAlignment(ParagraphAlignment.Left),
            Key.E when isShiftedCommand => EditCommands.SetAlignment(ParagraphAlignment.Center),
            Key.R when isShiftedCommand => EditCommands.SetAlignment(ParagraphAlignment.Right),
            _ => null,
        };
        if (command is null)
        {
            return false;
        }

        Execute(command);
        return true;
    }

    // On macOS, this is the command key alone.
    private static bool DeletesLine(PlatformHotkeyConfiguration shortcuts, KeyModifiers modifiers)
    {
        return OperatingSystem.IsMacOS()
            ? modifiers == shortcuts.CommandModifiers
            : modifiers == (shortcuts.CommandModifiers | KeyModifiers.Shift);
    }

    // Deletes everything between the caret and one end of the line on the screen.
    private void DeleteToLineEnd(bool isForward)
    {
        if (Document?.Selection.IsCollapsed is true)
        {
            MoveCaret(isForward ? CaretMovement.LineEnd : CaretMovement.LineStart, true);
        }

        // If the caret is at this end already, the edge between two lines disappears.
        Execute(isForward
            ? EditCommands.DeleteForward
            : EditCommands.DeleteBackward);
    }

    private bool ProcessEditKey(PlatformHotkeyConfiguration shortcuts, KeyEventArgs e)
    {
        if (e.Key is Key.Back or Key.Delete && DeletesLine(shortcuts, e.KeyModifiers))
        {
            DeleteToLineEnd(e.Key is Key.Delete);
            return true;
        }

        var isWord = e.KeyModifiers == shortcuts.WholeWordTextActionModifiers;
        var isPlain = e.KeyModifiers is KeyModifiers.None;
        var isShifted = e.KeyModifiers is KeyModifiers.Shift;
        if (e.Key is Key.Enter && (isPlain || isShifted))
        {
            Run(editor =>
            {
                editor.TypeLineEnd(isPlain);
                return true;
            });
            return true;
        }

        if (e.Key is Key.Tab && !AcceptsTab)
        {
            return false;
        }

        var command = e.Key switch
        {
            Key.Back when isWord => EditCommands.DeleteWordBackward,
            Key.Back when isPlain || isShifted => EditCommands.DeleteBackward,
            Key.Delete when isWord => EditCommands.DeleteWordForward,
            Key.Delete when isPlain => EditCommands.DeleteForward,
            Key.Tab when isPlain && _editor!.IsAtStartOfItem => EditCommands.Indent,
            Key.Tab when isShifted && _editor!.IsAtStartOfItem => EditCommands.Outdent,
            Key.Tab when isPlain && CanExecute(EditCommands.SelectNextCell) => EditCommands.SelectNextCell,
            Key.Tab when isShifted && CanExecute(EditCommands.SelectPreviousCell) => EditCommands.SelectPreviousCell,
            _ => null,
        };
        if (command is null)
        {
            return false;
        }

        if (e.Key is Key.Back or Key.Delete)
        {
            // The user is probably correcting the word.
            ReportTyping();
        }

        Execute(command);
        return true;
    }
}
