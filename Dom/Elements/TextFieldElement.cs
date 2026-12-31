using System;
using HyperText.Dom.Events;
using HyperText.Dom.Forms;

namespace HyperText.Dom.Elements;

/// <summary>The base of the elements that a user can type text into.</summary>
/// <remarks>
/// Some types of <see cref="InputElement" /> are not text. The members for the selection do not
/// work for them, and also not for mail addresses and numbers. All positions count UTF-16 code
/// units.
/// </remarks>
public abstract class TextFieldElement : FormFieldElement
{
    // Some changes that make the text shorter are not reported, so these can be behind its end.
    private int _selectionStart;
    private int _selectionEnd;
    private SelectionDirection _selectionDirection;
    private bool _isSelectEventQueued;
    private bool _isChangeEventQueued;

    // Null if the value is the text that the user has typed.
    private string? _typedText;

    /// <summary>The current value.</summary>
    public abstract string Value { get; set; }

    /// <summary>
    /// What a program can fill into the field, such as <c>email</c> or
    /// <c>shipping street-address</c>. This is an empty string if the <c>autocomplete</c> attribute
    /// is missing or not valid.
    /// </summary>
    public string Autocomplete
    {
        get => AutofillRules.Normalize(GetAttribute(HtmlAttribute.Autocomplete), this is InputElement { FieldKind: FieldKind.Hidden });
        set => SetAttribute(HtmlAttribute.Autocomplete, value);
    }

    /// <summary>
    /// The start of the selected text, or the place of the cursor. Null if the field is not text.
    /// </summary>
    /// <exception cref="DomException">The field is not text.</exception>
    public int? SelectionStart
    {
        get => HasSelection
            ? CurrentStart
            : null;
        set
        {
            var start = value ?? 0;
            SetSelectionRange(start, int.Max(CurrentEnd, start), _selectionDirection);
        }
    }

    /// <summary>
    /// The end of the selected text, or the place of the cursor. Null if the field is not text.
    /// </summary>
    /// <exception cref="DomException">The field is not text.</exception>
    public int? SelectionEnd
    {
        get => HasSelection
            ? CurrentEnd
            : null;
        set => SetSelectionRange(CurrentStart, value ?? 0, _selectionDirection);
    }

    /// <summary>Which end of the selection moves. Null if the field is not text.</summary>
    /// <exception cref="DomException">The field is not text.</exception>
    public SelectionDirection? SelectionDirection
    {
        get => HasSelection
            ? _selectionDirection
            : null;
        set => SetSelectionRange(CurrentStart, CurrentEnd, value ?? Forms.SelectionDirection.None);
    }

    // The type decides whether code can access the selection.
    private protected abstract bool HasSelection { get; }

    // Only a text that the user typed can be too long or too short.
    private protected bool IsLastChangeByUser { get; set; }

    // The text that the user sees and types. It differs from the value as long as it is not a valid
    // one, for example the start of a number.
    internal string VisibleText => _typedText ?? Value;

    private int CurrentStart => int.Min(_selectionStart, Value.Length);

    private int CurrentEnd => int.Min(_selectionEnd, Value.Length);

    private protected TextFieldElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }

    /// <summary>Selects the whole text. If the field is not text, nothing happens.</summary>
    public void Select()
    {
        if (HasSelection)
        {
            ChangeSelection(0, int.MaxValue, Forms.SelectionDirection.None);
        }
    }

    /// <summary>Selects a part of the text.</summary>
    /// <param name="start">Where the selection starts.</param>
    /// <param name="end">
    /// Where the selection ends. If this is before the start, it only moves the cursor.
    /// </param>
    /// <param name="direction">Which end moves when the user extends the selection.</param>
    /// <exception cref="DomException">The field is not text.</exception>
    public void SetSelectionRange(int start, int end, SelectionDirection direction = Forms.SelectionDirection.None)
    {
        RequireSelection();
        ChangeSelection(start, end, direction);
    }

    /// <summary>Replaces the selected text.</summary>
    /// <param name="replacement">The new text.</param>
    /// <exception cref="DomException">The field is not text.</exception>
    public void SetRangeText(string replacement)
    {
        SetRangeText(replacement, CurrentStart, CurrentEnd);
    }

    /// <summary>Replaces a part of the text.</summary>
    /// <param name="replacement">The new text.</param>
    /// <param name="start">The start of the part.</param>
    /// <param name="end">The end of the part.</param>
    /// <param name="selection">What is selected at the end.</param>
    /// <exception cref="DomException">
    /// The field is not text, or the end is before the start.
    /// </exception>
    public void SetRangeText(string replacement, int start, int end, ReplacementSelection selection = ReplacementSelection.Preserve)
    {
        RequireSelection();
        if (start > end)
        {
            throw new DomException(DomErrorKind.IndexSize, "The end of the text must not be before its start.");
        }

        var text = Value;
        start = int.Clamp(start, 0, text.Length);
        end = int.Clamp(end, 0, text.Length);
        var selectionStart = CurrentStart;
        var selectionEnd = CurrentEnd;
        ReplaceValue(string.Concat(text.AsSpan(0, start), replacement, text.AsSpan(end)));
        var newEnd = start + replacement.Length;
        switch (selection)
        {
            case ReplacementSelection.Preserve:
                selectionStart = MovePosition(selectionStart, start, end, newEnd, start);
                selectionEnd = MovePosition(selectionEnd, start, end, newEnd, newEnd);
                break;
            case ReplacementSelection.Select:
                selectionStart = start;
                selectionEnd = newEnd;
                break;
            case ReplacementSelection.Start:
                selectionStart = start;
                selectionEnd = start;
                break;
            case ReplacementSelection.End:
                selectionStart = newEnd;
                selectionEnd = newEnd;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(selection), selection, "The selection is not defined.");
        }

        ChangeSelection(selectionStart, selectionEnd, Forms.SelectionDirection.None);
    }

    // The control calls this for each key that the user presses, and reports the change with events
    // itself.
    internal virtual void ChangeValueByUser(string text)
    {
        ReplaceValue(text);
        _typedText = text == Value
            ? null
            : text;
        IsLastChangeByUser = true;
        WasChangedByUser = true;
    }

    // The user has selected another part of the visible text. Some types of fields do not report
    // this.
    internal void SelectByUser(int start, int end, SelectionDirection direction)
    {
        if (HasSelection)
        {
            ChangeSelection(start, end, direction);
        }
    }

    // The field has a new value now, which is also the visible text.
    private protected void ForgetTypedText()
    {
        _typedText = null;
        IsLastChangeByUser = false;
    }

    // Changes the value, but does not move the cursor.
    private protected abstract void ReplaceValue(string value);

    private protected void MoveCursorToEnd()
    {
        SetCursor(Value.Length);
    }

    private protected void SetCursor(int position)
    {
        _selectionStart = position;
        _selectionEnd = position;
        _selectionDirection = Forms.SelectionDirection.None;
        QueueChangeEvent();
    }

    // The problems of a text that the user has typed.
    private protected ValidityProblems FindLengthProblems(int minimum, int maximum)
    {
        var length = Value.Length;
        if (!IsLastChangeByUser || length == 0)
        {
            return ValidityProblems.None;
        }

        var problems = ValidityProblems.None;
        if (maximum >= 0 && length > maximum)
        {
            problems |= ValidityProblems.TooLong;
        }

        if (length < minimum)
        {
            problems |= ValidityProblems.TooShort;
        }

        return problems;
    }

    private static int MovePosition(int position, int start, int end, int newEnd, int positionInside)
    {
        if (position > end)
        {
            return position + newEnd - end;
        }

        return position > start
            ? positionInside
            : position;
    }

    private void RequireSelection()
    {
        if (!HasSelection)
        {
            throw new DomException(DomErrorKind.InvalidState, "A field of this type does not have a selection.");
        }
    }

    private void ChangeSelection(int start, int end, SelectionDirection direction)
    {
        end = int.Clamp(end, 0, Value.Length);
        start = int.Clamp(start, 0, end);
        if (start == CurrentStart && end == CurrentEnd && direction == _selectionDirection)
        {
            return;
        }

        _selectionStart = start;
        _selectionEnd = end;
        _selectionDirection = direction;
        Document.CompleteStateChange(this);
        if (!_isSelectEventQueued)
        {
            _isSelectEventQueued = true;
            Document.Microtasks.Enqueue(ReportSelection);
        }

        QueueChangeEvent();
    }

    // Several changes in a row cause one event of each kind. The event "select" does not report
    // that the cursor moved together with a new value.
    private void QueueChangeEvent()
    {
        if (!_isChangeEventQueued)
        {
            _isChangeEventQueued = true;
            Document.Microtasks.Enqueue(ReportSelectionChange);
        }
    }

    private void ReportSelection()
    {
        _isSelectEventQueued = false;
        var options = new EventOptions
        {
            Bubbles = true,
        };
        DispatchTrustedEvent(new Event("select", options));
    }

    private void ReportSelectionChange()
    {
        _isChangeEventQueued = false;
        var options = new EventOptions
        {
            Bubbles = true,
        };
        DispatchTrustedEvent(new Event("selectionchange", options));
    }
}
