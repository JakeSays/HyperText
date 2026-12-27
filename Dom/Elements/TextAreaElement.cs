using Std.Html.Dom.Forms;

namespace Std.Html.Dom.Elements;

public sealed partial class TextAreaElement
{
    // Null as long as the text between the tags counts. Line breaks are as code or the user entered them.
    private string? _value;

    /// <summary>Always <c>textarea</c>.</summary>
    public string Type { get; } = "textarea";

    /// <summary>The text that the field has before any change: the one between the tags.</summary>
    public string DefaultValue
    {
        get => GetChildText();
        set => TextContent = value;
    }

    /// <summary>The current text. Each line ends with a single line feed.</summary>
    public override string Value
    {
        get => LineBreaks.Normalize(_value ?? GetChildText(), "\n");
        set
        {
            var oldValue = Value;
            ReplaceValue(value);
            if (Value != oldValue)
            {
                MoveCursorToEnd();
            }
        }
    }

    /// <summary>The number of UTF-16 code units in the text.</summary>
    public int TextLength => Value.Length;

    /// <summary>A live list of the labels.</summary>
    public NodeList Labels => GetLabels();

    // The text as a form submits it. With the "wrap" attribute, the lines are as short as on the screen.
    internal string SubmittedValue => AsciiLetters.AreEqualIgnoringCase(Wrap, "hard")
        ? LineWrapper.Wrap(Value, Columns)
        : Value;

    private protected override bool HasSelection => true;

    private protected override bool CanValidate => !IsReadOnly;

    internal override void Reset()
    {
        _value = null;
        IsLastChangeByUser = false;
        WasChangedByUser = false;
        Document.CompleteStateChange(this);
    }

    private protected override void ReplaceValue(string value)
    {
        _value = value;
        IsLastChangeByUser = false;
        Document.CompleteStateChange(this);
    }

    private protected override void CopyState(Element copy)
    {
        base.CopyState(copy);
        ((TextAreaElement)copy)._value = _value;
    }

    private protected override ValidityProblems FindProblems()
    {
        return IsRequired && !IsReadOnly && !IsActuallyDisabled && Value is ""
            ? ValidityProblems.ValueMissing
            : FindLengthProblems(MinimumLength, MaximumLength);
    }
}
