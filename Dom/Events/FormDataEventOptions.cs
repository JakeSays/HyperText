using HyperText.Dom.Forms;

namespace HyperText.Dom.Events;

/// <summary>The properties of a new <see cref="FormDataEvent" />.</summary>
public sealed class FormDataEventOptions : EventOptions
{
    /// <summary>The entries of the form.</summary>
    public FormData FormData { get; set; }

    /// <summary>Creates options with default values for everything else.</summary>
    /// <param name="formData">The entries of the form.</param>
    public FormDataEventOptions(FormData formData)
    {
        FormData = formData;
    }
}
