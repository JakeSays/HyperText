namespace HyperText.Dom.Events;

/// <summary>
/// Something got or lost the focus: <c>focus</c>, <c>blur</c>, <c>focusin</c> and <c>focusout</c>.
/// </summary>
public class FocusEvent : UiEvent
{
    /// <summary>The other target that loses or gets the focus, or null.</summary>
    public EventTarget? RelatedTarget => OtherTarget;

    /// <summary>Creates an event.</summary>
    /// <param name="type">The type.</param>
    /// <param name="options">The other properties, or null for the default values.</param>
    public FocusEvent(string type, FocusEventOptions? options = null)
        : base(type, options)
    {
        OtherTarget = options?.RelatedTarget;
    }

    private protected override void SetValues(EventOptions options)
    {
        base.SetValues(options);
        if (options is FocusEventOptions values)
        {
            OtherTarget = values.RelatedTarget;
        }
    }
}
