namespace HyperText.Dom.Elements;

public sealed partial class ImageElement
{
    /// <summary>The form that the image belongs to, or null. The form does not submit it.</summary>
    public FormElement? Form => FormOwner;
}
