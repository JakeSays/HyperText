using System;
using System.Linq;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using HyperText.Editing.Carets;
using HyperText.Editing.Content;
using HyperText.Layout.Geometry;
using HyperText.Layout.Positions;
using HyperText.Layout.Text;

namespace HyperText.Editing.Fields;

// Edits the text of a text field: typing, deleting, selecting and undoing.
internal sealed class FieldEditor
{
    private const string NumberCharacters = "0123456789+-.eE";
    private const char LineBreak = '\n';

    private readonly FieldHistory _history;

    // The text after the last change by the user
    private string _knownText;

    // The text that the last "change" event has reported
    private string _reportedText;

    // Whether the next typed letter belongs to the same step as the last one.
    private bool _isTyping;

    // Where the user started to move up or down, in the direction of the lines
    private LayoutUnit? _linePlace;

    // The state before the text of an input method that the user has not confirmed yet, or null
    private FieldState? _composedState;

    public TextFieldElement Field { get; }

    public string Text => Field.VisibleText;

    public int Anchor { get; private set; }

    public FieldPosition Focus { get; private set; }

    public int Start => int.Min(Anchor, Focus.Offset);

    public int End => int.Max(Anchor, Focus.Offset);

    public bool HasSelection => Anchor != Focus.Offset;

    // A password does not appear on the clipboard.
    public string SelectedText => HasSelection && !IsPassword
        ? Text[Start..End]
        : "";

    public bool IsEditable => !Field.IsActuallyDisabled && Field is not (InputElement { IsReadOnly: true } or TextAreaElement { IsReadOnly: true });

    public bool HasSeveralLines => Field is TextAreaElement;

    public bool IsPassword => Field is InputElement { FieldKind: FieldKind.Password };

    public bool CanUndo => _history.CanUndo;

    public bool CanRedo => _history.CanRedo;

    // The part of the text that the user has not confirmed yet
    public int? CompositionStart => _composedState is { } state
        ? int.Min(state.Anchor, state.Focus)
        : null;

    private int MaximumLength => Field switch
    {
        InputElement { FieldKind: not FieldKind.Number, MaximumLength: >= 0 and var length } => length,
        TextAreaElement { MaximumLength: >= 0 and var length } => length,
        _ => int.MaxValue,
    };

    // The size of the history is in bytes.
    public FieldEditor(TextFieldElement field, long maximumHistorySize)
    {
        Field = field;
        _history = new FieldHistory(maximumHistorySize);
        _knownText = Text;
        _reportedText = Text;
        var start = field.SelectionStart ?? 0;
        Anchor = int.Min(start, Text.Length);
        Focus = new FieldPosition(int.Min(field.SelectionEnd ?? start, Text.Length));
    }

    // The value can have changed for another reason, for example because the user has reset the
    // form. The user cannot undo this.
    public void Update()
    {
        var text = Text;
        if (text == _knownText)
        {
            return;
        }

        _knownText = text;
        _reportedText = text;
        _history.Clear();
        _composedState = null;
        _isTyping = false;
        Anchor = int.Min(Anchor, text.Length);
        Focus = new FieldPosition(int.Min(Focus.Offset, text.Length));
    }

    public void Select(int anchor, FieldPosition focus)
    {
        Anchor = anchor;
        Focus = focus;
        _isTyping = false;
        _linePlace = null;
        ReportSelection();
    }

    public void SelectAll()
    {
        Select(0, new FieldPosition(Text.Length));
    }

    // Selects everything between two places of the mouse. After a double click, the selection
    // consists of whole words, and after another click of whole lines.
    public void Select(FieldPosition start, FieldPosition end, TextUnit unit)
    {
        if (unit is TextUnit.Letter)
        {
            Select(start.Offset, end);
            return;
        }

        var first = FindUnit(start.Offset, unit);
        var last = FindUnit(end.Offset, unit);
        if (last.Start < first.Start)
        {
            Select(first.End, new FieldPosition(last.Start));
        }
        else
        {
            Select(first.Start, new FieldPosition(int.Max(first.End, last.End)));
        }
    }

    // Adds the spaces after the selected word to the selection.
    public void IncludeSpaces()
    {
        if (!IsPassword)
        {
            Select(Anchor, new FieldPosition(WordRules.SkipSpaces(Text, Focus.Offset)));
        }
    }

    // Moves the caret, or the end of the selection. The text on the page is only necessary for
    // movements that depend on the lines.
    public void Move(CaretMovement movement, bool extendsSelection, FieldText? page, LayoutUnit visibleLength)
    {
        var linePlace = _linePlace;
        var target = FindTarget(movement, extendsSelection, page, visibleLength, ref linePlace);
        var anchor = extendsSelection
            ? Anchor
            : target.Offset;
        Select(anchor, target);
        _linePlace = linePlace;
    }

    // Replaces the selection. The result is false if nothing changes, because the field does not
    // allow any part of the text.
    public bool Insert(string text, bool isTyped)
    {
        if (!IsEditable)
        {
            return false;
        }

        Compose("");
        var insertion = Clean(text);
        if (insertion.Length == 0)
        {
            // If a text is too long for the rest of the field, the selected text still disappears,
            // as in Chrome. A wrong letter in a number does nothing.
            return HasSelection && Field is not InputElement { FieldKind: FieldKind.Number } && Delete(CaretMovement.PreviousLetter, null);
        }

        var isLetter = isTyped && insertion[0] != LineBreak && !HasSelection;
        Remember(isLetter);
        Replace(Start, End, insertion);
        _isTyping = isLetter;
        return true;
    }

    // Adds a text that the user has dropped before a character, and selects it.
    public bool Drop(string text, int offset)
    {
        Select(offset, new FieldPosition(offset));
        if (!Insert(text, false))
        {
            return false;
        }

        Select(offset, Focus);
        return true;
    }

    // Moves the selected text to another place in one step, so that the user can also reverse this
    // at once.
    public bool MoveSelection(int offset)
    {
        var start = Start;
        var end = End;
        if (!IsEditable || !HasSelection || (offset >= start && offset <= end))
        {
            return false;
        }

        Remember(false);
        var text = Text;
        var selection = text[start..end];
        var target = offset < start
            ? offset
            : offset - selection.Length;
        var rest = text.Remove(start, selection.Length);
        Field.ChangeValueByUser(rest.Insert(target, selection));
        _knownText = Text;
        Select(target, new FieldPosition(target + selection.Length));
        Field.ReportInputByUser();
        return true;
    }

    // Removes the selection, or else everything between the caret and the end of the movement.
    public bool Delete(CaretMovement movement, FieldText? page)
    {
        if (!IsEditable)
        {
            return false;
        }

        var start = Start;
        var end = End;
        if (!HasSelection)
        {
            LayoutUnit? linePlace = null;
            var target = movement is CaretMovement.PreviousLetter && start > 0
                ? Graphemes.FindBackspaceStart(Text, start)
                : FindTarget(movement, true, page, LayoutUnit.Zero, ref linePlace).Offset;
            start = int.Min(start, target);
            end = int.Max(end, target);
        }

        if (start == end)
        {
            return false;
        }

        Remember(false);
        Replace(start, end, "");
        return true;
    }

    // Replaces the whole text, for example with a suggestion.
    public bool ReplaceText(string text)
    {
        SelectAll();
        return text.Length > 0
            ? Insert(text, false)
            : Delete(CaretMovement.PreviousLetter, null);
    }

    public bool Undo()
    {
        return IsEditable && Restore(_history.Undo(CreateState()));
    }

    public bool Redo()
    {
        return IsEditable && Restore(_history.Redo(CreateState()));
    }

    // Displays a text of an input method in place of the selection, or removes it again.
    public void Compose(string text)
    {
        if (!IsEditable || (text.Length == 0 && _composedState is null))
        {
            return;
        }

        var original = _composedState ?? CreateState();
        if (_composedState is not null)
        {
            _composedState = null;
            Field.ChangeValueByUser(original.Text);
            _knownText = Text;
            Select(original.Anchor, new FieldPosition(original.Focus));
        }

        if (text.Length > 0)
        {
            Replace(Start, End, Clean(text));
            _composedState = original;
        }
    }

    // Reports a change after the user has left the field or has pressed the Enter key. This also
    // confirms the text of an input method.
    public void Complete()
    {
        _isTyping = false;
        if (_composedState is { } state)
        {
            _history.Add(state);
            _composedState = null;
        }

        if (Text != _reportedText)
        {
            _reportedText = Text;
            Field.ReportCompleteInput();
        }
    }

    // Moves the number of a field by some steps.
    public bool Step(int count)
    {
        if (!IsEditable || Field is not InputElement { FieldKind: FieldKind.Number, HasStep: true } input)
        {
            return false;
        }

        var state = CreateState();
        input.StepUp(count);
        if (Text == state.Text)
        {
            return false;
        }

        _history.Add(state);
        _knownText = Text;
        SelectAll();
        Field.WasChangedByUser = true;
        Field.ReportInputByUser();
        Complete();
        return true;
    }

    private TextRange FindUnit(int offset, TextUnit unit)
    {
        var text = Text;
        switch (unit)
        {
            case TextUnit.Letter:
                return new TextRange(offset, offset);
            case TextUnit.Word:
                // The start of a word would reveal something about a password.
                return IsPassword
                    ? new TextRange(0, text.Length)
                    : WordRules.Find(text, offset);
            case TextUnit.Paragraph:
                var start = offset == 0
                    ? 0
                    : text.LastIndexOf(LineBreak, offset - 1) + 1;
                return new TextRange(start, FindLineBreak(text, offset));
            default:
                throw new ArgumentOutOfRangeException(nameof(unit), unit, "The unit is not defined.");
        }
    }

    private FieldPosition FindTarget(CaretMovement movement, bool extendsSelection, FieldText? page, LayoutUnit visibleLength, ref LayoutUnit? linePlace)
    {
        var end = new FieldPosition(Text.Length);
        switch (movement)
        {
            case CaretMovement.LineUp:
                return page?.MoveLines(Focus, -1, ref linePlace) ?? default;
            case CaretMovement.LineDown:
                return page?.MoveLines(Focus, 1, ref linePlace) ?? end;
            case CaretMovement.PageUp:
                return page?.MoveLines(Focus, -page.CountVisibleLines(visibleLength), ref linePlace) ?? default;
            case CaretMovement.PageDown:
                return page?.MoveLines(Focus, page.CountVisibleLines(visibleLength), ref linePlace) ?? end;
        }

        linePlace = null;
        switch (movement)
        {
            case CaretMovement.PreviousLetter when HasSelection && !extendsSelection:
                // The first key press only goes to one end of the selection.
                return new FieldPosition(Start);
            case CaretMovement.NextLetter when HasSelection && !extendsSelection:
                return new FieldPosition(End);
            case CaretMovement.PreviousLetter:
            case CaretMovement.PreviousWord:
            case CaretMovement.PreviousParagraph:
                return new FieldPosition(FindPrevious(movement));
            case CaretMovement.NextLetter:
            case CaretMovement.NextWord:
            case CaretMovement.NextParagraph:
                return new FieldPosition(FindNext(movement));
            case CaretMovement.LineStart:
                return page?.FindLineEdge(Focus, false) ?? default;
            case CaretMovement.LineEnd:
                return page?.FindLineEdge(Focus, true) ?? end;
            case CaretMovement.DocumentStart:
                return default;
            case CaretMovement.DocumentEnd:
                return end;
            case CaretMovement.LineUp:
            case CaretMovement.LineDown:
            case CaretMovement.PageUp:
            case CaretMovement.PageDown:
            default:
                throw new ArgumentOutOfRangeException(nameof(movement), movement, "The movement is not defined.");
        }
    }

    private int FindPrevious(CaretMovement movement)
    {
        var text = Text;
        var offset = Focus.Offset;
        if (offset == 0)
        {
            return 0;
        }

        switch (movement)
        {
            case CaretMovement.PreviousLetter:
                return Graphemes.FindPrevious(text, offset);
            case CaretMovement.PreviousWord:
                return IsPassword
                    ? 0
                    : TextWords.FindStart(text, offset);
            case CaretMovement.PreviousParagraph:
                return offset == 1
                    ? 0
                    : text.LastIndexOf(LineBreak, offset - 2) + 1;
            default:
                throw new ArgumentOutOfRangeException(nameof(movement), movement, "The movement does not go back.");
        }
    }

    private int FindNext(CaretMovement movement)
    {
        var text = Text;
        var offset = Focus.Offset;
        if (offset == text.Length)
        {
            return offset;
        }

        switch (movement)
        {
            case CaretMovement.NextLetter:
                return Graphemes.FindNext(text, offset);
            case CaretMovement.NextWord when IsPassword:
                return text.Length;
            case CaretMovement.NextWord:
                return OperatingSystem.IsWindows()
                    ? TextWords.FindNextStart(text, offset)
                    : TextWords.FindEnd(text, offset);
            case CaretMovement.NextParagraph:
                return int.Min(text.Length, FindLineBreak(text, offset) + 1);
            default:
                throw new ArgumentOutOfRangeException(nameof(movement), movement, "The movement does not go forward.");
        }
    }

    // The next line break after a place, or the end of the text
    private static int FindLineBreak(string text, int offset)
    {
        var index = text.IndexOf(LineBreak, offset);
        return index < 0
            ? text.Length
            : index;
    }

    // Removes everything that the field cannot contain.
    private string Clean(string text)
    {
        text = text.ReplaceLineEndings("\n");
        if (!HasSeveralLines)
        {
            text = text.Replace(LineBreak, ' ');
        }

        if (Field is InputElement { FieldKind: FieldKind.Number })
        {
            text = string.Concat(text.Where(static character => NumberCharacters.Contains(character, StringComparison.Ordinal)));
        }

        var room = int.Max(0, MaximumLength - (Text.Length - (End - Start)));
        if (text.Length <= room)
        {
            return text;
        }

        // Only whole letters remain.
        var length = 0;
        while (length < room && Graphemes.FindNext(text, length) is var next && next <= room)
        {
            length = next;
        }

        return text[..length];
    }

    private void Replace(int start, int end, string replacement)
    {
        Field.ChangeValueByUser(string.Concat(Text.AsSpan(0, start), replacement, Text.AsSpan(end)));
        _knownText = Text;
        var offset = int.Min(start + replacement.Length, Text.Length);
        Select(offset, new FieldPosition(offset));
        Field.ReportInputByUser();
    }

    private FieldState CreateState()
    {
        return new FieldState(Text, Anchor, Focus.Offset);
    }

    // Several letters in a row are one step.
    private void Remember(bool isLetter)
    {
        if (!isLetter || !_isTyping)
        {
            _history.Add(CreateState());
        }
    }

    private bool Restore(FieldState? state)
    {
        if (state is null)
        {
            return false;
        }

        Field.ChangeValueByUser(state.Text);
        _knownText = Text;
        Select(state.Anchor, new FieldPosition(state.Focus));
        Field.ReportInputByUser();
        return true;
    }

    private void ReportSelection()
    {
        var direction = Focus.Offset < Anchor
            ? SelectionDirection.Backward
            : SelectionDirection.Forward;
        Field.SelectByUser(Start, End, direction);
    }
}
