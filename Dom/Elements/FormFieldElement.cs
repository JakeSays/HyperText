using HyperText.Dom.Events;
using HyperText.Dom.Forms;

namespace HyperText.Dom.Elements;

/// <summary>The base of the elements that a form contains and submits.</summary>
public abstract class FormFieldElement : HtmlElement
{
    private string _customError = "";

    /// <summary>The form that the field belongs to, or null.</summary>
    /// <remarks>
    /// This is not always an ancestor. The <c>form</c> attribute can contain the ID of another
    /// form, and in broken markup a field belongs to the form that was open at its place.
    /// </remarks>
    public FormElement? Form => FormOwner;

    /// <summary>
    /// Whether the value is checked before the form is submitted. This is false for disabled and
    /// read-only fields, and for elements whose value does not come from the user.
    /// </summary>
    public bool WillValidate => CanValidate && !IsActuallyDisabled && !IsInDataList;

    /// <summary>What is wrong with the value.</summary>
    public ValidityProblems Validity
    {
        get
        {
            var problems = FindProblems();
            return _customError is ""
                ? problems
                : problems | ValidityProblems.CustomError;
        }
    }

    /// <summary>
    /// A text for the user about what is wrong with the value. It is empty if the value is valid or
    /// is not checked.
    /// </summary>
    public string ValidationMessage
    {
        get
        {
            var problems = Validity;
            if (!WillValidate || problems is ValidityProblems.None)
            {
                return "";
            }

            if (_customError is not "")
            {
                return _customError;
            }

            var message = ValidationMessages.GetMessage(this, problems, ValidationTexts.English);
            return Document.Host?.GetValidationMessage(this, problems, message) ?? message;
        }
    }

    // A style sheet can display errors only in fields that the user has worked with.
    internal bool WasChangedByUser { get; set; }

    // Whether this kind of field has a value that can be wrong.
    private protected virtual bool CanValidate => true;

    private protected FormFieldElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }

    /// <summary>Checks the value. If it is wrong, the event <c>invalid</c> reports that.</summary>
    /// <returns>True if the value is valid or is not checked.</returns>
    public bool CheckValidity()
    {
        return CheckValidity(out _);
    }

    /// <summary>
    /// Checks the value as <see cref="CheckValidity()" /> does. If it is wrong, the host displays
    /// that to the user, unless a listener prevents it.
    /// </summary>
    /// <returns>True if the value is valid or is not checked.</returns>
    public bool ReportValidity()
    {
        if (CheckValidity(out var isHandled))
        {
            return true;
        }

        if (!isHandled)
        {
            Document.Host?.ReportInvalidField(this, this, ValidationMessage);
        }

        return false;
    }

    /// <summary>Declares the value to be wrong, or ends that state.</summary>
    /// <param name="message">
    /// The message for the user, or an empty string if nothing is wrong.
    /// </param>
    public void SetCustomValidity(string message)
    {
        _customError = LineBreaks.Normalize(message, "\n");
        Document.CompleteStateChange(this);
    }

    // The value is wrong if this returns false. In this case, a listener can have handled the
    // problem already.
    internal bool CheckValidity(out bool isHandled)
    {
        isHandled = false;
        if (!WillValidate || Validity is ValidityProblems.None)
        {
            return true;
        }

        isHandled = SendInvalidEvent();
        return false;
    }

    // Returns to the state that the markup describes.
    internal virtual void Reset()
    {
    }

    // The events after each complete change of a field by the user.
    internal void ReportChangeByUser()
    {
        ReportInputByUser();
        ReportCompleteInput();
    }

    // The event for a part of a change, for example for each letter.
    internal void ReportInputByUser()
    {
        var options = new EventOptions
        {
            Bubbles = true,
            IsComposed = true,
        };
        DispatchTrustedEvent(new Event("input", options));
    }

    // The event for the whole change, for example when the user leaves a text field.
    internal void ReportCompleteInput()
    {
        var options = new EventOptions
        {
            Bubbles = true,
        };
        DispatchTrustedEvent(new Event("change", options));
    }

    private protected virtual ValidityProblems FindProblems()
    {
        return ValidityProblems.None;
    }
}
