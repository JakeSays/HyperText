using HyperText.Dom.CustomElements;

namespace HyperText.Dom.Elements;

// The members for custom elements that are form fields.
public partial class HtmlElement
{
    // Whether the definition of the element makes it a form field.
    internal bool IsCustomField => IsCustomOrPrecustomized && Extras!.Custom!.Definition!.IsFormAssociated;

    internal ElementInternals? Internals => Extras?.Custom?.Internals;

    /// <summary>
    /// Creates the object for what only the custom element itself decides, such as its value in a
    /// form. Usually the constructor of a <see cref="CustomElement" /> does this.
    /// </summary>
    /// <returns>The object.</returns>
    /// <exception cref="DomException">
    /// The element does not have a definition for its own tag, the definition does not allow this,
    /// or the object exists already.
    /// </exception>
    public ElementInternals AttachInternals()
    {
        if (IsValue is not null || !IsCustomOrPrecustomized)
        {
            throw new DomException(DomErrorKind.NotSupported, $"The element {this} is not a custom one with a tag of its own.");
        }

        var custom = CreateCustomData();
        if (custom.Definition!.ForbidsInternals)
        {
            throw new DomException(DomErrorKind.NotSupported, $"The definition of the element {this} does not allow this.");
        }

        if (custom.Internals is not null)
        {
            throw new DomException(DomErrorKind.NotSupported, $"The object for the element {this} exists already.");
        }

        custom.Internals = new ElementInternals(this);
        return custom.Internals;
    }

    /// <summary>
    /// Returns the state of a custom form field, for a host that keeps unfinished forms.
    /// </summary>
    /// <returns>
    /// The state, or null if the element is not such a field or did not define a state.
    /// </returns>
    public FormFieldValue? GetFormState()
    {
        return Internals?.State;
    }

    /// <summary>
    /// Restores a former state of a custom form field. For any other element, nothing happens.
    /// </summary>
    /// <param name="state">The result of an earlier <see cref="GetFormState" />.</param>
    /// <param name="reason">Why the host does this.</param>
    public void RestoreFormState(FormFieldValue state, FormRestoreReason reason)
    {
        if (IsCustom && IsCustomField)
        {
            using var operation = ChangeOperation.Begin();
            EnqueueReaction(behavior => behavior.OnFormStateRestored(state, reason));
        }
    }

    // Notifies the behavior of another form, and of being disabled, if that is new.
    internal void ReportFormState()
    {
        var custom = CreateCustomData();
        var form = FormOwner;
        if (custom.ReportedForm != form)
        {
            custom.ReportedForm = form;
            EnqueueReaction(behavior => behavior.OnFormChanged(form));
        }

        var isDisabled = IsActuallyDisabled;
        if (custom.IsReportedDisabled != isDisabled)
        {
            custom.IsReportedDisabled = isDisabled;
            EnqueueReaction(behavior => behavior.OnDisabledChanged(isDisabled));
        }
    }
}
