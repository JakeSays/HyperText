using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using HyperText.Dom.Addresses;
using HyperText.Dom.CustomElements;
using HyperText.Dom.Events;
using HyperText.Dom.Forms;
// The form itself has a property with the name "Encoding".
using TextEncoding = System.Text.Encoding;

namespace HyperText.Dom.Elements;

public sealed partial class FormElement
{
    private const string DialogMethod = "dialog";
    private const string PostMethod = "post";
    private const string BoundaryPrefix = "----FormBoundary";
    private const int BoundaryByteCount = 16;

    // Each of these prevents an endless loop, because a listener can call the same method again.
    private bool _isCollecting;
    private bool _isSendingEvents;
    private bool _isResetting;

    /// <summary>
    /// The address that receives the data, from the <c>action</c> attribute. If this is missing, the value is the address of
    /// the document.
    /// </summary>
    public string Action
    {
        get => GetSubmissionAddress(HtmlAttribute.Action);
        set => SetAttribute(HtmlAttribute.Action, value);
    }

    /// <summary>A live collection of the fields that belong to the form. Image buttons are not included.</summary>
    public FormControlsCollection Elements => CollectionCache.GetCollection(this, new CollectionKey(CollectionKind.Fields), () => new FormControlsCollection(this));

    /// <summary>The number of <see cref="Elements" />.</summary>
    public int Count => Elements.Count;

    /// <summary>Returns a field by its position.</summary>
    /// <param name="index">The position, starting at 0.</param>
    /// <returns>The field, or null if the position is outside of the form.</returns>
    public Element? this[int index] => Elements[index];

    /// <summary>Finds the first field or image of the form with an id or a name.</summary>
    /// <param name="name">The id or name.</param>
    /// <returns>The element, or null if the name does not occur.</returns>
    public Element? this[string name]
    {
        get
        {
            if (Elements.FindByName(name) is { } field)
            {
                return field;
            }

            foreach (var element in GetOwnedElements())
            {
                if (element is ImageElement image && (image.Id == name || image.NameAttribute == name))
                {
                    return image;
                }
            }

            return null;
        }
    }

    // The first button that submits the form. A browser marks it as the default one.
    internal HtmlElement? DefaultButton
    {
        get
        {
            foreach (var element in GetOwnedElements())
            {
                if (element is ButtonElement { Type: "submit" } or InputElement { FieldKind: FieldKind.Submit or FieldKind.Image })
                {
                    return (HtmlElement)element;
                }
            }

            return null;
        }
    }

    /// <summary>
    /// Submits the form at once. This skips the check of the values and the event <c>submit</c>. The host decides whether
    /// the data goes anywhere.
    /// </summary>
    public void Submit()
    {
        Send(null);
    }

    /// <summary>Submits the form as if the user had clicked a button.</summary>
    /// <param name="submitter">The button, or null.</param>
    /// <exception cref="ArgumentException">The element is not a button that submits a form.</exception>
    /// <exception cref="DomException">The button does not belong to this form.</exception>
    public void RequestSubmit(HtmlElement? submitter = null)
    {
        if (submitter is not null)
        {
            RequireSubmitter(submitter);
        }

        Submit(submitter);
    }

    /// <summary>Returns all fields to their first state, unless a listener of the event <c>reset</c> prevents it.</summary>
    public void Reset()
    {
        using var operation = ChangeOperation.Begin();
        ResetFields();
    }

    // For a click on a button, where custom elements learn about the reset a little later.
    internal void ResetFields()
    {
        if (_isResetting)
        {
            return;
        }

        _isResetting = true;
        try
        {
            var options = new EventOptions
            {
                Bubbles = true,
                IsCancelable = true,
            };
            if (!DispatchTrustedEvent(new Event("reset", options)))
            {
                return;
            }

            foreach (var field in GetFields())
            {
                if (field.IsCustomField)
                {
                    field.EnqueueReaction(behavior => behavior.OnFormReset());
                }

                (field as FormFieldElement)?.Reset();
            }
        }
        finally
        {
            _isResetting = false;
        }
    }

    /// <summary>Checks the values of all fields. The event <c>invalid</c> reports each wrong one.</summary>
    /// <returns>True if all values are valid.</returns>
    public bool CheckValidity()
    {
        return CheckFields(false);
    }

    /// <summary>
    /// Checks the values of all fields. If some are wrong, the host displays the first one to the user, unless a listener
    /// prevents it.
    /// </summary>
    /// <returns>True if all values are valid.</returns>
    public bool ReportValidity()
    {
        return CheckFields(true);
    }

    // The user has pressed the Enter key in a field. This activates the default button. A form that lacks one only reacts if it consists of a single line of text, because
    // otherwise the user is probably not finished yet.
    internal void SubmitByEnter(HtmlElement field)
    {
        var button = DefaultButton;
        if (button is not null)
        {
            button.ClickByUser(0, 0);
            return;
        }

        var lineCount = 0;
        foreach (var element in GetOwnedElements())
        {
            if (IsSingleLine(element))
            {
                lineCount++;
            }
        }

        if (lineCount == 1 && IsSingleLine(field))
        {
            Submit(null);
        }
    }

    // The result of a user's action, with a check of the values and an event.
    internal void Submit(HtmlElement? submitter)
    {
        if (!IsConnected || _isCollecting || _isSendingEvents)
        {
            return;
        }

        _isSendingEvents = true;
        try
        {
            var skipsValidation = SkipsValidation || submitter?.HasAttribute(HtmlAttribute.Formnovalidate) is true;
            foreach (var field in GetFields())
            {
                (field as FormFieldElement)?.WasChangedByUser = true;
            }

            if (!skipsValidation && !ReportValidity())
            {
                return;
            }

            var options = new SubmitEventOptions
            {
                Bubbles = true,
                IsCancelable = true,
                Submitter = submitter,
            };
            if (!DispatchTrustedEvent(new SubmitEvent("submit", options)))
            {
                return;
            }
        }
        finally
        {
            _isSendingEvents = false;
        }

        Send(submitter);
    }

    internal void RequireSubmitter(HtmlElement submitter)
    {
        if (submitter is not (ButtonElement { Type: "submit" } or InputElement { FieldKind: FieldKind.Submit or FieldKind.Image }))
        {
            throw new ArgumentException("The element is not a button that submits a form.", nameof(submitter));
        }

        if (submitter.FormOwner != this)
        {
            throw new DomException(DomErrorKind.NotFound, "The button does not belong to this form.");
        }
    }

    // The result is null if the entries are being collected already, which a listener can cause.
    internal FormData? CollectData(HtmlElement? submitter, TextEncoding? encoding)
    {
        if (_isCollecting)
        {
            return null;
        }

        _isCollecting = true;
        try
        {
            var collector = new FormDataCollector(submitter, encoding ?? TextEncoding.UTF8);
            foreach (var field in GetFields())
            {
                collector.Add(field);
            }

            var options = new FormDataEventOptions(collector.Data)
            {
                Bubbles = true,
            };
            DispatchTrustedEvent(new FormDataEvent("formdata", options));
            return collector.Data;
        }
        finally
        {
            _isCollecting = false;
        }
    }

    private static bool IsSingleLine(Element element)
    {
        return element is InputElement { FieldKind: var kind } && (FieldRules.IsText(kind) || kind is
            FieldKind.Date or
            FieldKind.Month or
            FieldKind.Week or
            FieldKind.Time or
            FieldKind.LocalDateTime or
            FieldKind.Number);
    }

    // The value of the button counts, and then the one of the form.
    private static string GetSetting(HtmlElement? submitter, HtmlAttribute submitterAttribute, KeywordRules submitterRules, string formValue)
    {
        return submitter?.HasAttribute(submitterAttribute) is true
            ? submitterRules.Find(submitter.GetAttribute(submitterAttribute)) ?? formValue
            : formValue;
    }

    private void Send(HtmlElement? submitter)
    {
        if (!IsConnected || _isCollecting)
        {
            return;
        }

        var encoding = ChooseEncoding();
        if (CollectData(submitter, encoding) is not { } data || !IsConnected)
        {
            return;
        }

        var method = GetSetting(submitter, HtmlAttribute.Formmethod, AttributeKeywords.SubmitterMethod, Method);
        if (method is DialogMethod)
        {
            CloseDialog(submitter);
            return;
        }

        var action = submitter?.HasAttribute(HtmlAttribute.Formaction) is true
            ? submitter.GetAttribute(HtmlAttribute.Formaction)
            : GetAttribute(HtmlAttribute.Action);
        var address = string.IsNullOrEmpty(action)
            ? WebAddress.Parse(Document.Address)
            : Document.ResolveAddress(action);

        // A script never runs.
        if (address?.Scheme is null or "javascript")
        {
            return;
        }

        var type = GetSetting(submitter, HtmlAttribute.Formenctype, AttributeKeywords.SubmitterEncoding, Enctype);
        var target = GetTarget(submitter?.GetAttribute(HtmlAttribute.Formtarget) ?? GetAttribute(HtmlAttribute.Target));
        var encoder = new FormEncoder(encoding);
        var submission = method is PostMethod
            ? CreatePostSubmission(submitter, address, target, data, encoder, type)
            : CreateGetSubmission(submitter, address, target, data, encoder);
        Document.Host?.SubmitForm(submission);
    }

    private FormSubmission CreateGetSubmission(HtmlElement? submitter, WebAddress address, string target, FormData data, FormEncoder encoder)
    {
        var query = encoder.EncodeForAddress(data);
        switch (address.Scheme)
        {
            case "mailto":
                // Mail programs do not know the plus sign.
                address.Query = query.Replace("+", "%20", StringComparison.Ordinal);
                break;
            case "http" or "https" or "ws" or "wss" or "data":
                address.Query = query;
                break;
        }

        return new FormSubmission(this, submitter, address, target, data, null, default);
    }

    private FormSubmission CreatePostSubmission(HtmlElement? submitter, WebAddress address, string target, FormData data, FormEncoder encoder, string type)
    {
        if (address.Scheme is "mailto")
        {
            AddMailBody(address, data, encoder, type);
            return new FormSubmission(this, submitter, address, target, data, null, default);
        }

        if (address.Scheme is not ("http" or "https"))
        {
            return new FormSubmission(this, submitter, address, target, data, null, default);
        }

        switch (type)
        {
            case FormEncoder.AddressType:
                var pairs = TextEncoding.ASCII.GetBytes(encoder.EncodeForAddress(data));
                return new FormSubmission(this, submitter, address, target, data, type, pairs);
            case FormEncoder.PlainTextType:
                var text = encoder.GetBytes(encoder.EncodeAsText(data));
                return new FormSubmission(this, submitter, address, target, data, type, text);
            case FormEncoder.MultipartType:
                var boundary = BoundaryPrefix + Convert.ToHexString(RandomNumberGenerator.GetBytes(BoundaryByteCount));
                var parts = encoder.EncodeAsMultipart(data, boundary);
                return new FormSubmission(this, submitter, address, target, data, $"{type}; boundary={boundary}", parts);
            default:
                throw new ArgumentOutOfRangeException(nameof(type), type, "The type of the body is not defined.");
        }
    }

    // The data becomes the text of a new message.
    private static void AddMailBody(WebAddress address, FormData data, FormEncoder encoder, string type)
    {
        var body = type is FormEncoder.PlainTextType
            ? PercentEncoder.Path.Encode(encoder.EncodeAsText(data))
            : encoder.EncodeForAddress(data);
        var prefix = string.IsNullOrEmpty(address.Query)
            ? ""
            : $"{address.Query}&";
        address.Query = $"{prefix}body={body}";
    }

    // The "accept-charset" attribute can list several encodings, and the first known one counts.
    private TextEncoding ChooseEncoding()
    {
        var encoding = Document.Encoding;
        if (GetAttribute(HtmlAttribute.AcceptCharset) is { } labels)
        {
            encoding = null;
            foreach (var range in MemoryExtensions.AsSpan(labels).SplitAny(AsciiWhiteSpace.Characters))
            {
                encoding ??= Document.EncodingFinder(labels[range]);
            }
        }

        // Forms never use an encoding with two bytes for each letter.
        return encoding is null or UnicodeEncoding
            ? TextEncoding.UTF8
            : encoding;
    }

    private void CloseDialog(HtmlElement? submitter)
    {
        var ancestor = Parent;
        while (ancestor is not null and not DialogElement)
        {
            ancestor = ancestor.Parent;
        }

        var result = submitter is InputElement { FieldKind: FieldKind.Image } image
            ? $"{image.ClickX},{image.ClickY}"
            : submitter?.GetAttribute(HtmlAttribute.Value);
        (ancestor as DialogElement)?.Close(result);
    }

    private bool CheckFields(bool reportsProblem)
    {
        HtmlElement? first = null;
        var isValid = true;
        foreach (var field in GetFields())
        {
            if (!CheckField(field, out var isHandled))
            {
                isValid = false;
                first ??= isHandled
                    ? null
                    : field;
            }
        }

        if (reportsProblem && first is { IsConnected: true })
        {
            if (first is FormFieldElement field)
            {
                Document.Host?.ReportInvalidField(field, field, field.ValidationMessage);
            }

            first.Internals?.ReportProblem();
        }

        return isValid;
    }

    private static bool CheckField(HtmlElement element, out bool isHandled)
    {
        if (element is FormFieldElement field)
        {
            return field.CheckValidity(out isHandled);
        }

        isHandled = false;
        return element.Internals?.CheckValidity(out isHandled) is not false;
    }

    // Listeners can change the document, so this is a copy.
    private List<HtmlElement> GetFields()
    {
        var fields = new List<HtmlElement>();
        foreach (var element in GetOwnedElements())
        {
            if (element is FormFieldElement or HtmlElement { IsCustomField: true })
            {
                fields.Add((HtmlElement)element);
            }
        }

        return fields;
    }

    private IEnumerable<Element> GetOwnedElements()
    {
        var root = GetRoot();
        for (var node = root; node is not null; node = node.GetNext(root))
        {
            if (node is Element element && element.FormOwner == this)
            {
                yield return element;
            }
        }
    }
}
