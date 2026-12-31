using HyperText.Dom.Elements;

namespace HyperText.Dom.CustomElements;

/// <summary>
/// What a program adds to an element with a certain name, such as <c>my-button</c>. A derived class
/// overrides the methods that are useful for it.
/// </summary>
/// <remarks>
/// <para>
/// A <see cref="CustomElementRegistry" /> connects the name with the class. An element can be older
/// than its definition, so this object is separate from the <see cref="Element" />.
/// </para>
/// <para>
/// The methods run at the end of the operation that caused them, in the order that the HTML
/// Standard defines. They can change the document.
/// </para>
/// </remarks>
public abstract class CustomElement
{
    /// <summary>The element.</summary>
    public HtmlElement Element { get; }

    /// <summary>Creates the object for an element.</summary>
    /// <param name="element">The element, which the registry passes to the factory.</param>
    protected CustomElement(HtmlElement element)
    {
        Element = element;
    }

    /// <summary>The element became a part of a document.</summary>
    protected internal virtual void OnConnected()
    {
    }

    /// <summary>The element left its document.</summary>
    protected internal virtual void OnDisconnected()
    {
    }

    /// <summary>
    /// The element has another place in the same document, because of
    /// <see cref="ContainerNode.MoveBefore" />. If a class does not override this method, the move
    /// counts as leaving the document and coming back.
    /// </summary>
    protected internal virtual void OnMoved()
    {
        OnDisconnected();
        OnConnected();
    }

    /// <summary>The element belongs to another document now.</summary>
    /// <param name="previousDocument">The former document.</param>
    protected internal virtual void OnAdopted(Document previousDocument)
    {
    }

    /// <summary>
    /// One of the attributes in <see cref="ElementDefinitionOptions.ObservedAttributes" /> has a
    /// new value. For each one that exists already, this is also called after the object was
    /// created.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="oldValue">The former value, or null if the attribute is new.</param>
    /// <param name="newValue">The value, or null if the attribute was removed.</param>
    protected internal virtual void OnAttributeChanged(AttributeName name, string? oldValue, string? newValue)
    {
    }

    /// <summary>The element belongs to another form. Only form fields get this call.</summary>
    /// <param name="form">The form, or null if there is none anymore.</param>
    protected internal virtual void OnFormChanged(FormElement? form)
    {
    }

    /// <summary>
    /// The element became disabled or enabled, because of its own attribute or a <c>fieldset</c>
    /// around it. Only form fields get this call.
    /// </summary>
    /// <param name="isDisabled">Whether the element is disabled now.</param>
    protected internal virtual void OnDisabledChanged(bool isDisabled)
    {
    }

    /// <summary>The form returns to its first state. Only form fields get this call.</summary>
    protected internal virtual void OnFormReset()
    {
    }

    /// <summary>
    /// The host restores a former state of the field, which
    /// <see cref="ElementInternals.SetFormValue(FormFieldValue, FormFieldValue)" /> defined. Only
    /// form fields get this call.
    /// </summary>
    /// <param name="state">The state.</param>
    /// <param name="reason">Why the host does this.</param>
    protected internal virtual void OnFormStateRestored(FormFieldValue state, FormRestoreReason reason)
    {
    }
}
