using HyperText.Dom.Forms;

namespace HyperText.Dom.Events;

/// <summary>
/// The entries of a form were collected. A listener can change them before the form is submitted.
/// </summary>
public class FormDataEvent : Event
{
    /// <summary>The entries.</summary>
    public FormData FormData { get; private set; }

    /// <summary>Creates an event.</summary>
    /// <param name="type">The type.</param>
    /// <param name="options">The entries and the other properties.</param>
    public FormDataEvent(string type, FormDataEventOptions options)
        : base(type, options)
    {
        FormData = options.FormData;
    }

    private protected override void SetValues(EventOptions options)
    {
        if (options is FormDataEventOptions values)
        {
            FormData = values.FormData;
        }
    }
}
