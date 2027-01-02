using System;
using HyperText.Dom;
using HyperText.Editing.Carets;
using HyperText.Editing.Commands;
using HyperText.Editing.Formats;
using HyperText.Layout.Geometry;
using HyperText.Layout.Positions;
using HyperText.Ui.Common.Accessibility;
using HyperText.Ui.Common.Hosting;

namespace HyperText.Ui.Common.Editor;

// Passes the text at the caret to a screen reader. Avalonia cannot pass on the caret itself. A
// screen reader repeats typed letters on its own.
public partial class EditorController
{
    internal override bool IsEditable => true;

    internal override void ReplaceText(string text)
    {
        SelectAll();
        Execute(EditCommands.InsertText(text));
    }

    // The user has moved the caret, or the end of the selection. Null stands for an unknown
    // previous place.
    private void SpeakMovement(CaretMovement movement, bool extendsSelection, DomPosition? previousFocus)
    {
        if (Host.ScreenReader is not { } reader || FindCaret() is not { } caret)
        {
            return;
        }

        if (extendsSelection)
        {
            if (previousFocus is { } start)
            {
                SpeakSelection(reader, start, caret.Position);
            }

            return;
        }

        reader.Speak(movement switch
        {
            CaretMovement.PreviousLetter
                or CaretMovement.NextLetter
                or CaretMovement.LineStart
                or CaretMovement.LineEnd => DescribeText(FindTextBeside(caret, CaretMovement.NextLetter)),
            CaretMovement.PreviousWord or CaretMovement.NextWord => DescribeText(FindTextBeside(caret, CaretMovement.NextWord)),
            CaretMovement.LineUp
                or CaretMovement.LineDown
                or CaretMovement.PageUp
                or CaretMovement.PageDown
                or CaretMovement.PreviousParagraph
                or CaretMovement.NextParagraph
                or CaretMovement.DocumentStart
                or CaretMovement.DocumentEnd => FindLineText(caret),
            _ => throw new ArgumentOutOfRangeException(nameof(movement), movement, "The movement is not defined."),
        });
    }

    // The caret is in another cell.
    private void SpeakLine()
    {
        if (Host.ScreenReader is { } reader && FindCaret() is { } caret)
        {
            reader.Speak(FindLineText(caret));
        }
    }

    // The text that a key is going to delete. It is only necessary for an active screen reader, and
    // null otherwise.
    private string? FindDeletedText(EditCommand command)
    {
        if (Host.ScreenReader is null || FindCaret() is not { } caret)
        {
            return null;
        }

        if (FindSelection() is { } selection)
        {
            return PlainTextBuilder.Build(selection, true);
        }

        CaretMovement? movement = null;
        if (command == EditCommands.DeleteBackward)
        {
            movement = CaretMovement.PreviousLetter;
        }
        else if (command == EditCommands.DeleteWordBackward)
        {
            movement = CaretMovement.PreviousWord;
        }
        else if (command == EditCommands.DeleteForward)
        {
            movement = CaretMovement.NextLetter;
        }
        else if (command == EditCommands.DeleteWordForward)
        {
            movement = CaretMovement.NextWord;
        }

        return movement is { } direction
            ? DescribeText(FindTextBeside(caret, direction))
            : null;
    }

    private void SpeakFormat(EditCommand command)
    {
        if (Host.ScreenReader is not { } reader || State is not { } state)
        {
            return;
        }

        var labels = SpokenLabels;
        if (command == EditCommands.ToggleBold)
        {
            SpeakFormat(reader, labels.Bold, state.Text.Bold);
        }
        else if (command == EditCommands.ToggleItalic)
        {
            SpeakFormat(reader, labels.Italic, state.Text.Italic);
        }
        else if (command == EditCommands.ToggleUnderline)
        {
            SpeakFormat(reader, labels.Underline, state.Text.Underline);
        }
        else if (command == EditCommands.ToggleStrikeThrough)
        {
            SpeakFormat(reader, labels.StrikeThrough, state.Text.StrikeThrough);
        }
        else if (command == EditCommands.ToggleBulletedList)
        {
            SpeakFormat(reader, labels.BulletedList, state.Paragraph.BulletedList);
        }
        else if (command == EditCommands.ToggleNumberedList)
        {
            SpeakFormat(reader, labels.NumberedList, state.Paragraph.NumberedList);
        }
        else if (command == EditCommands.ToggleQuote)
        {
            SpeakFormat(reader, labels.Quote, state.Paragraph.Quote);
        }
    }

    private void SpeakFormat(IScreenReader reader, string name, FormatState state)
    {
        var text = state is FormatState.On
            ? SpokenLabels.SwitchedOn
            : SpokenLabels.SwitchedOff;
        reader.Speak(SpokenLabels.Insert(text, name));
    }

    // If the end of the selection comes closer to its start, the text between the two places is not
    // selected anymore.
    private void SpeakSelection(IScreenReader reader, DomPosition previousFocus, DomPosition focus)
    {
        if (Document?.Selection.Anchor is not { } anchor)
        {
            return;
        }

        var direction = focus.CompareTo(previousFocus);
        var isShorter = direction * previousFocus.CompareTo(anchor) < 0 && direction * focus.CompareTo(anchor) <= 0;
        var text = FindText(previousFocus, focus);
        if (text.Length > 0)
        {
            var label = isShorter
                ? SpokenLabels.NotSelected
                : SpokenLabels.Selected;
            reader.Speak(SpokenLabels.Insert(label, DescribeText(text)));
        }
    }

    // A space alone would be silent, and an empty text stands for the end of a line.
    private string DescribeText(string text)
    {
        if (text.Trim().Length > 0)
        {
            return text.Trim();
        }

        return text.Contains(' ', StringComparison.Ordinal)
            ? SpokenLabels.Space
            : SpokenLabels.Blank;
    }

    private string FindLineText(CaretPosition caret)
    {
        if (CreateMover() is not { } mover)
        {
            return "";
        }

        var start = Move(mover, caret, CaretMovement.LineStart);
        var end = Move(mover, caret, CaretMovement.LineEnd);
        var text = FindText(start.Position, end.Position).Trim();
        return text.Length == 0
            ? SpokenLabels.Blank
            : text;
    }

    private string FindTextBeside(CaretPosition caret, CaretMovement movement)
    {
        return CreateMover() is { } mover
            ? FindText(caret.Position, Move(mover, caret, movement).Position)
            : "";
    }

    private static CaretPosition Move(CaretMover mover, CaretPosition caret, CaretMovement movement)
    {
        LayoutUnit? horizontalPlace = null;
        return mover.Move(caret, movement, LayoutUnit.Zero, ref horizontalPlace);
    }

    private string FindText(DomPosition start, DomPosition end)
    {
        const char NoBreakSpace = '\u00A0';
        return CurrentPage is { } page && PageSelection.Create(page.Text, start, end) is { } range
            ? PlainTextBuilder.Build(range, true).Replace(NoBreakSpace, ' ')
            : "";
    }
}
