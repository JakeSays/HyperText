namespace HyperText.Dom.Svg;

public abstract partial class SvgAnimationElement
{
    /// <summary>
    /// The element that changes. The <c>href</c> attribute refers to it. If the attribute is
    /// missing, the parent changes. The value is null if the target is not an element of SVG.
    /// </summary>
    public SvgElement? TargetElement
    {
        get
        {
            var target = LinkText is null
                ? Parent
                : FindLinkTarget();
            return target as SvgElement;
        }
    }
}
