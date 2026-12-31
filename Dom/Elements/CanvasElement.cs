namespace HyperText.Dom.Elements;

public sealed partial class CanvasElement
{
    private const int DefaultWidth = 300;
    private const int DefaultHeight = 150;

    /// <summary>
    /// The number in the <c>width</c> attribute. If this is missing or not valid, the value is 300.
    /// </summary>
    public int Width
    {
        get => GetNonNegativeInteger(HtmlAttribute.Width, DefaultWidth);
        set => SetNonNegativeInteger(HtmlAttribute.Width, value, DefaultWidth);
    }

    /// <summary>
    /// The number in the <c>height</c> attribute. If this is missing or not valid, the value is
    /// 150.
    /// </summary>
    public int Height
    {
        get => GetNonNegativeInteger(HtmlAttribute.Height, DefaultHeight);
        set => SetNonNegativeInteger(HtmlAttribute.Height, value, DefaultHeight);
    }
}
