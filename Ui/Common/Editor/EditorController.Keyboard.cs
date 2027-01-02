using HyperText.Editing.Carets;
using HyperText.Editing.Commands;
using HyperText.Editing.Paragraphs;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Editor;

// The keys of the editor. They are the same as in the text boxes of the operating system, together
// with the usual shortcuts of mail programs.
public partial class EditorController
{
    internal override bool EnterText(string? typedText)
    {
        if (_editor is null || RemoveControlCharacters(typedText) is not { Length: > 0 } text)
        {
            return false;
        }

        ReportTyping();
        Run(editor =>
        {
            editor.RemoveComposition();
            editor.Type(text);
            return true;
        });
        ReportTypedText(text);
        return true;
    }

    private protected override bool ActivatesLinks(InputModifiers modifiers)
    {
        return modifiers == Host.Shortcuts.CommandModifiers;
    }

    /// <summary>
    /// Runs the command for a key, for example for a format or a movement of the caret. While an
    /// input method composes a text, all keys belong to the input method.
    /// </summary>
    /// <param name="keyInput">The key that the user has pressed.</param>
    /// <returns>True if the key had an effect.</returns>
    protected override bool ProcessKey(KeyInput keyInput)
    {
        // The input method uses all keys while the user composes a text.
        if (_editor is null or { HasComposition: true })
        {
            return false;
        }

        var shortcuts = Host.Shortcuts;
        if (keyInput.Key is InputKey.Escape && _handle is not null)
        {
            StopResizing();
            return true;
        }

        return base.ProcessKey(keyInput)
            || ProcessClipboardKey(shortcuts, keyInput)
            || ProcessHistoryKey(shortcuts, keyInput)
            || ProcessFormatKey(shortcuts, keyInput)
            || ProcessCaretKey(shortcuts, keyInput)
            || ProcessEditKey(shortcuts, keyInput);
    }

    private bool ProcessClipboardKey(KeyboardShortcuts shortcuts, KeyInput keyInput)
    {
        if (shortcuts.Matches(ShortcutKind.Cut, keyInput))
        {
            _ = Cut();
            return true;
        }

        if (keyInput.Key is InputKey.V && keyInput.Modifiers == (shortcuts.CommandModifiers | InputModifiers.Shift))
        {
            _ = PasteAsPlainText();
            return true;
        }

        if (shortcuts.Matches(ShortcutKind.Paste, keyInput))
        {
            _ = Paste();
            return true;
        }

        return false;
    }

    private bool ProcessHistoryKey(KeyboardShortcuts shortcuts, KeyInput keyInput)
    {
        if (shortcuts.Matches(ShortcutKind.Undo, keyInput))
        {
            Execute(EditCommands.Undo);
            return true;
        }

        if (shortcuts.Matches(ShortcutKind.Redo, keyInput))
        {
            Execute(EditCommands.Redo);
            return true;
        }

        return false;
    }

    private bool ProcessCaretKey(KeyboardShortcuts shortcuts, KeyInput keyInput)
    {
        if (FindMovement(shortcuts, keyInput, out var extendsSelection) is not { } movement)
        {
            return false;
        }

        var previousFocus = Document?.Selection.Focus;
        MoveCaret(movement, extendsSelection);
        SpeakMovement(movement, extendsSelection, previousFocus);
        return true;
    }

    private bool ProcessFormatKey(KeyboardShortcuts shortcuts, KeyInput keyInput)
    {
        var isCommand = keyInput.Modifiers == shortcuts.CommandModifiers;
        var isShiftedCommand = keyInput.Modifiers == (shortcuts.CommandModifiers | InputModifiers.Shift);
        var command = keyInput.Key switch
        {
            InputKey.B when isCommand => EditCommands.ToggleBold,
            InputKey.I when isCommand => EditCommands.ToggleItalic,
            InputKey.U when isCommand => EditCommands.ToggleUnderline,
            InputKey.OemOpenBrackets when isCommand => EditCommands.Outdent,
            InputKey.OemCloseBrackets when isCommand => EditCommands.Indent,
            InputKey.OemPipe or InputKey.OemBackslash when isCommand => EditCommands.ClearFormat,
            InputKey.D5 when isShiftedCommand => EditCommands.ToggleStrikeThrough,
            InputKey.D7 when isShiftedCommand => EditCommands.ToggleNumberedList,
            InputKey.D8 when isShiftedCommand => EditCommands.ToggleBulletedList,
            InputKey.D9 when isShiftedCommand => EditCommands.ToggleQuote,
            InputKey.L when isShiftedCommand => EditCommands.SetAlignment(ParagraphAlignment.Left),
            InputKey.E when isShiftedCommand => EditCommands.SetAlignment(ParagraphAlignment.Center),
            InputKey.R when isShiftedCommand => EditCommands.SetAlignment(ParagraphAlignment.Right),
            _ => null,
        };
        if (command is null)
        {
            return false;
        }

        Execute(command);
        SpeakFormat(command);
        return true;
    }

    // Deletes everything between the caret and one end of the line on the screen.
    private void DeleteToLineEnd(bool isForward)
    {
        if (Document?.Selection.IsCollapsed is true)
        {
            var movement = isForward
                ? CaretMovement.LineEnd
                : CaretMovement.LineStart;
            MoveCaret(movement, true);
        }

        // If the caret is at this end already, the edge between two lines disappears.
        var command = isForward
            ? EditCommands.DeleteForward
            : EditCommands.DeleteBackward;
        ExecuteDeletion(command);
    }

    private void ExecuteDeletion(EditCommand command)
    {
        var text = FindDeletedText(command);
        Execute(command);
        if (text is not null)
        {
            Host.ScreenReader?.Speak(text);
        }
    }

    private bool ProcessEditKey(KeyboardShortcuts shortcuts, KeyInput keyInput)
    {
        if (keyInput.Key is InputKey.Back or InputKey.Delete && DeletesLine(shortcuts, keyInput.Modifiers))
        {
            DeleteToLineEnd(keyInput.Key is InputKey.Delete);
            return true;
        }

        var isWord = keyInput.Modifiers == shortcuts.WordModifiers;
        var isPlain = keyInput.Modifiers is InputModifiers.None;
        var isShifted = keyInput.Modifiers is InputModifiers.Shift;
        if (keyInput.Key is InputKey.Enter && (isPlain || isShifted))
        {
            Run(editor =>
            {
                editor.TypeLineEnd(isPlain);
                return true;
            });
            return true;
        }

        if (keyInput.Key is InputKey.Tab && !AcceptsTab)
        {
            return false;
        }

        var command = keyInput.Key switch
        {
            InputKey.Back when isWord => EditCommands.DeleteWordBackward,
            InputKey.Back when isPlain || isShifted => EditCommands.DeleteBackward,
            InputKey.Delete when isWord => EditCommands.DeleteWordForward,
            InputKey.Delete when isPlain => EditCommands.DeleteForward,
            InputKey.Tab when isPlain && _editor!.IsAtStartOfItem => EditCommands.Indent,
            InputKey.Tab when isShifted && _editor!.IsAtStartOfItem => EditCommands.Outdent,
            InputKey.Tab when isPlain && CanExecute(EditCommands.SelectNextCell) => EditCommands.SelectNextCell,
            InputKey.Tab when isShifted && CanExecute(EditCommands.SelectPreviousCell) => EditCommands.SelectPreviousCell,
            _ => null,
        };
        if (command is null)
        {
            return false;
        }

        if (keyInput.Key is InputKey.Back or InputKey.Delete)
        {
            // The user is probably correcting the word.
            ReportTyping();
            ExecuteDeletion(command);
            return true;
        }

        Execute(command);
        SpeakLine();
        return true;
    }
}
