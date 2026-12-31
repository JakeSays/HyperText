using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;

namespace HyperText.Dom.CustomElements;

/// <summary>
/// What only a custom element itself decides: its value in a form, its validity, its states and its
/// default role for screen readers. <see cref="HtmlElement.AttachInternals" /> creates this object.
/// </summary>
/// <remarks>
/// The members for forms are only for elements whose definition says
/// <see cref="ElementDefinitionOptions.IsFormAssociated" />. An <c>aria-</c> attribute or
/// <c>role</c> attribute in the markup wins over the property here.
/// </remarks>
public sealed partial class ElementInternals
{
    private readonly HtmlElement _element;
    private readonly Dictionary<HtmlAttribute, string> _ariaTexts = [];
    private readonly Dictionary<HtmlAttribute, ImmutableArray<WeakReference<Element>>> _ariaElements = [];

    private ValidityProblems _problems;
    private string _message = "";
    private HtmlElement? _anchor;

    /// <summary>The shadow root of the element, or null.</summary>
    public ShadowRoot? ShadowRoot => _element.ShadowRoot;

    /// <summary>The states of the element, which a style sheet can use.</summary>
    public CustomStateSet States { get; }

    /// <summary>The form that the element belongs to, or null.</summary>
    /// <exception cref="DomException">The element is not a form field.</exception>
    public FormElement? Form
    {
        get
        {
            RequireField();
            return _element.FormOwner;
        }
    }

    /// <summary>
    /// Whether the value is checked before the form is submitted. This is false for a disabled
    /// field.
    /// </summary>
    /// <exception cref="DomException">The element is not a form field.</exception>
    public bool WillValidate
    {
        get
        {
            RequireField();
            return IsChecked;
        }
    }

    /// <summary>What is wrong with the value, as <see cref="SetValidity" /> declared it.</summary>
    /// <exception cref="DomException">The element is not a form field.</exception>
    public ValidityProblems Validity
    {
        get
        {
            RequireField();
            return _problems;
        }
    }

    /// <summary>The message for the user about the value, or an empty string.</summary>
    /// <exception cref="DomException">The element is not a form field.</exception>
    public string ValidationMessage
    {
        get
        {
            RequireField();
            return _message;
        }
    }

    /// <summary>A live list of the labels.</summary>
    /// <exception cref="DomException">The element is not a form field.</exception>
    public NodeList Labels
    {
        get
        {
            RequireField();
            return _element.GetLabels();
        }
    }

    // What a form submits, or null for nothing.
    internal FormFieldValue? Value { get; private set; }

    // What the host can keep to create the same state later.
    internal FormFieldValue? State { get; private set; }

    private bool IsChecked => !_element.IsActuallyDisabled && !_element.HasAttribute(HtmlAttribute.Readonly) && !_element.IsInDataList;

    internal ElementInternals(HtmlElement element)
    {
        _element = element;
        States = new CustomStateSet(element);
    }

    /// <summary>Sets what the form submits. The user's state is the same value.</summary>
    /// <param name="value">The value, or null to submit nothing.</param>
    /// <exception cref="DomException">The element is not a form field.</exception>
    public void SetFormValue(FormFieldValue? value)
    {
        SetFormValue(value, value);
    }

    /// <summary>
    /// Sets what the form submits, and the state of the field if that is something else.
    /// </summary>
    /// <param name="value">The value, or null to submit nothing.</param>
    /// <param name="state">
    /// What <see cref="CustomElement.OnFormStateRestored" /> gets later. For example, a field for
    /// colors can submit a number and keep the text of the user.
    /// </param>
    /// <exception cref="DomException">The element is not a form field.</exception>
    public void SetFormValue(FormFieldValue? value, FormFieldValue? state)
    {
        RequireField();
        Value = value;
        State = state;
        _element.Document.CompleteStateChange(_element);
    }

    /// <summary>Declares what is wrong with the value.</summary>
    /// <param name="problems">
    /// The problems, or <see cref="ValidityProblems.None" /> if the value is valid.
    /// </param>
    /// <param name="message">
    /// The message for the user. This is necessary if there is a problem.
    /// </param>
    /// <param name="anchor">
    /// The element inside of the shadow tree to display the message at, or null.
    /// </param>
    /// <exception cref="DomException">
    /// The element is not a form field, or the anchor is not inside of it.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// There is a problem, but the message is empty.
    /// </exception>
    public void SetValidity(ValidityProblems problems, string message = "", HtmlElement? anchor = null)
    {
        RequireField();
        if (problems is not ValidityProblems.None && message is "")
        {
            throw new ArgumentException("The user needs a message about the problem.", nameof(message));
        }

        if (anchor is not null && (anchor == _element || !_element.ContainsWithShadows(anchor)))
        {
            throw new DomException(DomErrorKind.NotFound, "The anchor is not inside of the element.");
        }

        _problems = problems;
        _anchor = anchor;
        _message = problems is ValidityProblems.None
            ? ""
            : LineBreaks.Normalize(message, "\n");
        _element.Document.CompleteStateChange(_element);
    }

    /// <summary>Checks the value. If it is wrong, the event <c>invalid</c> reports that.</summary>
    /// <returns>True if the value is valid or is not checked.</returns>
    /// <exception cref="DomException">The element is not a form field.</exception>
    public bool CheckValidity()
    {
        RequireField();
        return CheckValidity(out _);
    }

    /// <summary>
    /// Checks the value as <see cref="CheckValidity()" /> does. If it is wrong, the host displays
    /// that to the user, unless a listener prevents it.
    /// </summary>
    /// <returns>True if the value is valid or is not checked.</returns>
    /// <exception cref="DomException">The element is not a form field.</exception>
    public bool ReportValidity()
    {
        RequireField();
        if (CheckValidity(out var isHandled))
        {
            return true;
        }

        if (!isHandled)
        {
            ReportProblem();
        }

        return false;
    }

    // The value is wrong if this returns false. In this case, a listener can have handled the
    // problem already.
    internal bool CheckValidity(out bool isHandled)
    {
        isHandled = false;
        if (!IsChecked || _problems is ValidityProblems.None)
        {
            return true;
        }

        isHandled = _element.SendInvalidEvent();
        return false;
    }

    internal void ReportProblem()
    {
        _element.Document.Host?.ReportInvalidField(_element, _anchor ?? _element, _message);
    }

    internal void AddEntries(FormData data)
    {
        if (Value?.Data is { } entries)
        {
            data.AddRange(entries);
            return;
        }

        if (_element.GetAttribute(HtmlAttribute.Name) is not { Length: > 0 } name)
        {
            return;
        }

        if (Value?.File is { } file)
        {
            data.Append(name, file);
        }
        else if (Value?.Text is { } text)
        {
            data.Append(name, text);
        }
    }

    // The generated properties for screen readers use the next methods. Their names are those of
    // the same methods of an element, which use attributes.

    private string? GetAttribute(HtmlAttribute attribute)
    {
        return _ariaTexts.GetValueOrDefault(attribute);
    }

    private void SetOptionalAttribute(HtmlAttribute attribute, string? value)
    {
        if (value is null)
        {
            _ariaTexts.Remove(attribute);
        }
        else
        {
            _ariaTexts[attribute] = value;
        }

        _element.Document.CompleteStateChange(_element);
    }

    private Element? GetReference(HtmlAttribute attribute)
    {
        return GetReferences(attribute) is [var element, ..]
            ? element
            : null;
    }

    private void SetReference(HtmlAttribute attribute, Element? element)
    {
        ImmutableArray<Element>? elements = element is null
            ? null
            : [element];
        SetReferences(attribute, elements);
    }

    private ImmutableArray<Element>? GetReferences(HtmlAttribute attribute)
    {
        if (!_ariaElements.TryGetValue(attribute, out var references))
        {
            return null;
        }

        var elements = ImmutableArray.CreateBuilder<Element>(references.Length);
        foreach (var reference in references)
        {
            if (reference.TryGetTarget(out var element))
            {
                elements.Add(element);
            }
        }

        return elements.ToImmutable();
    }

    private void SetReferences(HtmlAttribute attribute, ImmutableArray<Element>? elements)
    {
        if (elements is { } newElements)
        {
            _ariaElements[attribute] = [.. newElements.Select(element => new WeakReference<Element>(element))];
        }
        else
        {
            _ariaElements.Remove(attribute);
        }

        _element.Document.CompleteStateChange(_element);
    }

    private void RequireField()
    {
        if (!_element.IsCustomField)
        {
            throw new DomException(DomErrorKind.NotSupported, "The definition of the element does not make it a form field.");
        }
    }
}
