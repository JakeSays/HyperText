using System;
using System.Collections.Immutable;
using HyperText.Dom.Forms;

namespace HyperText.Dom.Elements;

// The value and the state. The attributes only describe the initial state: after the user or code
// changed something, the element keeps its own.
public sealed partial class InputElement
{
    private const string FakeDirectory = "C:\\fakepath\\";
    private const string CheckedValue = "on";
    private const string UnknownModeMessage = "The mode of the value is not defined.";

    // Null as long as the attribute decides.
    private string? _value;
    private bool? _isChecked;

    // Whether the user or code changed the state. Then the attribute does not have an effect
    // anymore.
    private bool _isCheckedStateDirty;

    private bool _isIndeterminate;
    private ImmutableArray<HostFile> _files = [];

    /// <summary>
    /// The current value. For a button or a hidden field, this is the <c>value</c> attribute, and
    /// for a check box or radio button the value that the form submits. For files, it only contains
    /// the name of the first one.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A new value is changed to be valid for the type. For example, a field for numbers becomes
    /// empty if the value is not a number.
    /// </para>
    /// <para>
    /// A field for colors converts every color of CSS, such as <c>red</c>, to the form that its
    /// <c>alpha</c> and <c>colorspace</c> attributes select. This needs a document that a control
    /// displays, or one with an object of the class <c>DocumentStyles</c> from the library
    /// <c>HyperText.Style</c>. In all others, only colors such as <c>#ff0000</c> are valid.
    /// </para>
    /// </remarks>
    /// <exception cref="DomException">
    /// The field is for files, and the new value is not empty.
    /// </exception>
    public override string Value
    {
        get => FieldRules.GetValueMode(FieldKind) switch
        {
            FieldValueMode.Value => _value ?? Sanitize(DefaultValue),
            FieldValueMode.Attribute => DefaultValue,
            FieldValueMode.AttributeOrOn => GetAttribute(HtmlAttribute.Value) ?? CheckedValue,
            FieldValueMode.FileName => _files is [var file, ..]
                ? FakeDirectory + file.Name
                : "",
            _ => throw new InvalidOperationException(UnknownModeMessage),
        };
        set
        {
            switch (FieldRules.GetValueMode(FieldKind))
            {
                case FieldValueMode.Value:
                    var oldValue = Value;
                    ReplaceValue(value);
                    if (Value != oldValue)
                    {
                        MoveCursorToEnd();
                    }

                    break;
                case FieldValueMode.Attribute:
                case FieldValueMode.AttributeOrOn:
                    SetAttribute(HtmlAttribute.Value, value);
                    break;
                case FieldValueMode.FileName:
                    if (value is not "")
                    {
                        throw new DomException(DomErrorKind.InvalidState, "Only the user can choose a file.");
                    }

                    Files = [];
                    break;
                default:
                    throw new InvalidOperationException(UnknownModeMessage);
            }
        }
    }

    /// <summary>
    /// Whether a check box or radio button is on. Of the radio buttons in a group, only one can be
    /// on.
    /// </summary>
    public bool IsChecked
    {
        get => _isChecked ?? HasAttribute(HtmlAttribute.Checked);
        set
        {
            _isCheckedStateDirty = true;
            _isChecked = value;
            Document.CompleteStateChange(this);
            RadioGroups.SeparateIfNecessary(this);
        }
    }

    /// <summary>
    /// Whether a check box looks neither on nor off. This does not change its state.
    /// </summary>
    public bool IsIndeterminate
    {
        get => _isIndeterminate;
        set
        {
            _isIndeterminate = value;
            Document.CompleteStateChange(this);
        }
    }

    /// <summary>The chosen files. The list is always empty for other types of fields.</summary>
    public ImmutableArray<HostFile> Files
    {
        get => _files;
        set
        {
            if (FieldKind is FieldKind.File)
            {
                _files = value;
                Document.CompleteStateChange(this);
            }
        }
    }

    /// <summary>
    /// The URI that this button submits the form to, from the <c>formaction</c> attribute. If this
    /// is missing, the value is the URI of the document.
    /// </summary>
    public string FormAction
    {
        get => GetSubmissionUri(HtmlAttribute.Formaction);
        set => SetAttribute(HtmlAttribute.Formaction, value);
    }

    /// <summary>The suggestions that the <c>list</c> attribute refers to, or null.</summary>
    public DataListElement? DataList => FieldRules.CanHaveSuggestions(FieldKind) && GetAttribute(HtmlAttribute.List) is { } id
        ? FindReferencedElement(id) as DataListElement
        : null;

    /// <summary>A live list of the labels, or null for a hidden field.</summary>
    public NodeList? Labels => FieldKind is FieldKind.Hidden
        ? null
        : GetLabels();

    internal FieldKind FieldKind => FieldRules.GetKind(Type);

    private protected override bool HasSelection => FieldRules.HasSelection(FieldKind);

    internal InputElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
        document.HasRadioButtons |= FieldKind is FieldKind.RadioButton;
    }

    // For the other buttons of a group. They follow the attribute again if it changes later.
    internal void Uncheck()
    {
        _isChecked = false;
        Document.CompleteStateChange(this);
    }

    internal override void Reset()
    {
        _value = null;
        _isChecked = null;
        _isCheckedStateDirty = false;
        _files = [];
        _dateParts = null;
        HasBadInput = false;
        ForgetTypedText();
        WasChangedByUser = false;
        Document.CompleteStateChange(this);
        RadioGroups.SeparateIfNecessary(this);
    }

    internal override void ChangeValueByUser(string text)
    {
        base.ChangeValueByUser(text);
        HasBadInput = FieldKind is FieldKind.Number && text is not "" && Value is "";
    }

    private protected override void ReplaceValue(string value)
    {
        _value = Sanitize(value);
        _dateParts = null;
        HasBadInput = false;
        ForgetTypedText();
        Document.CompleteStateChange(this);
    }

    private protected override void CopyState(Element copy)
    {
        base.CopyState(copy);
        var target = (InputElement)copy;
        target._value = _value;
        target._isChecked = _isChecked;
        target._isCheckedStateDirty = _isCheckedStateDirty;
        target._isIndeterminate = _isIndeterminate;
        target._files = _files;
    }

    private protected override void UpdateAfterAttributeChange(AttributeName name, string? oldValue)
    {
        base.UpdateAfterAttributeChange(name, oldValue);
        switch (name.Attribute)
        {
            case HtmlAttribute.Type:
                ChangeKind(FieldRules.GetKind(AttributeKeywords.InputType.Find(oldValue) ?? ""));
                break;
            case HtmlAttribute.Checked when !_isCheckedStateDirty:
                _isChecked = null;
                RadioGroups.SeparateIfNecessary(this);
                break;
            case HtmlAttribute.Name or HtmlAttribute.Form:
                RadioGroups.SeparateIfNecessary(this);
                break;
            case HtmlAttribute.Multiple or HtmlAttribute.Min or HtmlAttribute.Max or HtmlAttribute.Step when _value is not null:
                _value = Sanitize(_value);
                break;
            case HtmlAttribute.Alpha or HtmlAttribute.Colorspace when FieldKind is FieldKind.Color:
                if (_value is not null)
                {
                    _value = Sanitize(_value);
                }

                Document.CompleteStateChange(this);
                break;
        }
    }

    // The value of the old type can live on in the attribute, and the other way round.
    private void ChangeKind(FieldKind oldKind)
    {
        var newKind = FieldKind;
        if (oldKind == newKind)
        {
            return;
        }

        _dateParts = null;
        Document.HasRadioButtons |= newKind is FieldKind.RadioButton;
        var hadValue = FieldRules.GetValueMode(oldKind) is FieldValueMode.Value;
        var mode = FieldRules.GetValueMode(newKind);
        if (hadValue && mode is FieldValueMode.Attribute or FieldValueMode.AttributeOrOn && _value is not (null or ""))
        {
            SetAttribute(HtmlAttribute.Value, _value);
        }

        _value = hadValue && mode is FieldValueMode.Value && _value is not null
            ? Sanitize(_value)
            : null;
        if (mode is not FieldValueMode.FileName)
        {
            _files = [];
        }

        if (!FieldRules.HasSelection(oldKind) && FieldRules.HasSelection(newKind))
        {
            SetCursor(0);
        }

        RadioGroups.SeparateIfNecessary(this);
    }

    private string Sanitize(string value)
    {
        var kind = FieldKind;
        if (kind is FieldKind.MailAddress && IsMultiple)
        {
            var addresses = value.Split(',');
            for (var i = 0; i < addresses.Length; i++)
            {
                addresses[i] = FieldRules.Sanitize(kind, addresses[i]);
            }

            return string.Join(',', addresses);
        }

        if (kind is FieldKind.Color && Document.ColorFormatter is { } format)
        {
            return format(this, value);
        }

        var sanitized = FieldRules.Sanitize(kind, value);
        return kind is FieldKind.Range
            ? LimitToRange(sanitized)
            : sanitized;
    }
}
