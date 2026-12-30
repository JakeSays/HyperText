namespace HyperText.Dom.Elements;

public sealed partial class LegendElement
{
    /// <summary>The form that the group belongs to, or null.</summary>
    public FormElement? Form => (Parent as FieldSetElement)?.Form;
}
