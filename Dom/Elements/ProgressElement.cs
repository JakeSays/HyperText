namespace HyperText.Dom.Elements;

public sealed partial class ProgressElement
{
    private const int UnknownPosition = -1;

    /// <summary>
    /// The completed part, from 0 to <see cref="Maximum" />. If the <c>value</c> attribute is missing, the progress is
    /// unknown and this is 0.
    /// </summary>
    public double Value
    {
        get => double.Clamp(GetNumber(HtmlAttribute.Value, 0), 0, Maximum);
        set => SetNumber(HtmlAttribute.Value, value);
    }

    /// <summary>The completed part from 0 to 1, or -1 if the progress is unknown.</summary>
    public double Position => HasAttribute(HtmlAttribute.Value)
        ? Value / Maximum
        : UnknownPosition;

    /// <summary>A live list of the labels.</summary>
    public NodeList Labels => GetLabels();
}
