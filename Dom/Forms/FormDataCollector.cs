using System;
using System.Globalization;
using System.Text;
using HyperText.Dom.Elements;

namespace HyperText.Dom.Forms;

// Collects what the fields of a form contain at the moment.
internal sealed class FormDataCollector
{
    // Old servers find the encoding in a hidden field with this name.
    private const string CharacterSetName = "_charset_";
    private const string DefaultFileType = "application/octet-stream";

    private readonly HtmlElement? _submitter;
    private readonly Encoding _encoding;

    public FormData Data { get; } = new();

    public FormDataCollector(HtmlElement? submitter, Encoding encoding)
    {
        _submitter = submitter;
        _encoding = encoding;
    }

    public void Add(HtmlElement field)
    {
        if (field.IsActuallyDisabled || field.IsInDataList)
        {
            return;
        }

        switch (field)
        {
            case { IsCustomField: true }:
                field.Internals?.AddEntries(Data);
                break;
            case InputElement input:
                AddInput(input);
                break;
            case SelectElement select:
                AddOptions(select);
                break;
            case TextAreaElement textArea when textArea.NameAttribute is not "":
                Data.Append(textArea.NameAttribute, textArea.SubmittedValue);
                AddDirection(textArea, textArea.DirectionName);
                break;
            case ButtonElement button when button == _submitter && button.NameAttribute is not "":
                Data.Append(button.NameAttribute, button.Value);
                break;
        }
    }

    private void AddInput(InputElement input)
    {
        var name = input.NameAttribute;
        var kind = input.FieldKind;
        if (kind is FieldKind.Image)
        {
            AddClickPosition(input, name);
            return;
        }

        if (name is "")
        {
            return;
        }

        switch (kind)
        {
            case FieldKind.Submit:
                if (input == _submitter)
                {
                    Data.Append(name, input.Value);
                    AddDirection(input, input.DirectionName);
                }

                break;
            case FieldKind.Reset:
            case FieldKind.Button:
                break;
            case FieldKind.CheckBox:
            case FieldKind.RadioButton:
                if (input.IsChecked)
                {
                    Data.Append(name, input.Value);
                }

                break;
            case FieldKind.File:
                AddFiles(input, name);
                break;
            case FieldKind.Hidden:
                var isCharacterSet = AsciiLetters.AreEqualIgnoringCase(name, CharacterSetName);
                var hiddenValue = isCharacterSet
                    ? GetEncodingName()
                    : input.Value;
                Data.Append(name, hiddenValue);
                AddDirection(input, input.DirectionName);
                break;
            case FieldKind.Text:
            case FieldKind.Search:
            case FieldKind.Telephone:
            case FieldKind.WebAddress:
            case FieldKind.MailAddress:
            case FieldKind.Password:
                Data.Append(name, input.Value);
                AddDirection(input, input.DirectionName);
                break;
            case FieldKind.Date:
            case FieldKind.Month:
            case FieldKind.Week:
            case FieldKind.Time:
            case FieldKind.LocalDateTime:
            case FieldKind.Number:
            case FieldKind.Range:
            case FieldKind.Color:
                Data.Append(name, input.Value);
                break;
            default:
                throw new InvalidOperationException("The type of the field is not defined.");
        }
    }

    // The standard uses capital letters for this one, and .NET does not.
    private string GetEncodingName()
    {
        return _encoding is UTF8Encoding
            ? "UTF-8"
            : _encoding.WebName;
    }

    // The place that the user clicked, as two entries.
    private void AddClickPosition(InputElement input, string name)
    {
        if (input != _submitter)
        {
            return;
        }

        var prefix = name is ""
            ? ""
            : $"{name}.";
        Data.Append($"{prefix}x", input.ClickX.ToString(CultureInfo.InvariantCulture));
        Data.Append($"{prefix}y", input.ClickY.ToString(CultureInfo.InvariantCulture));
    }

    // If the user did not choose a file, the entry is an empty one.
    private void AddFiles(InputElement input, string name)
    {
        if (input.Files.IsEmpty)
        {
            Data.Append(name, new HostFile("", DefaultFileType, ReadOnlyMemory<byte>.Empty));
            return;
        }

        foreach (var file in input.Files)
        {
            var path = file.RelativePath is ""
                ? null
                : file.RelativePath;
            Data.Append(name, file, path);
        }
    }

    private void AddOptions(SelectElement select)
    {
        if (select.NameAttribute is "")
        {
            return;
        }

        foreach (var element in select.SelectedOptions)
        {
            if (element is OptionElement { IsActuallyDisabled: false } option)
            {
                Data.Append(select.NameAttribute, option.Value);
            }
        }
    }

    // A field can have a second entry for the direction of its text.
    private void AddDirection(FormFieldElement field, string name)
    {
        if (name is not "")
        {
            var direction = DirectionRules.IsRightToLeft(field)
                ? "rtl"
                : "ltr";
            Data.Append(name, direction);
        }
    }
}
