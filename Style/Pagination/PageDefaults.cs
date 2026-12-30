namespace HyperText.Style.Pagination;

// The paper and the margins that the host chose for printed pages, in CSS pixels.
internal sealed class PageDefaults
{
    public float Width { get; }

    public float Height { get; }

    public float MarginTop { get; }

    public float MarginRight { get; }

    public float MarginBottom { get; }

    public float MarginLeft { get; }

    // Whether the margins win over those of the document.
    public bool HasFixedMargins { get; }

    public PageDefaults(float width, float height, float marginTop, float marginRight, float marginBottom, float marginLeft, bool hasFixedMargins)
    {
        Width = width;
        Height = height;
        MarginTop = marginTop;
        MarginRight = marginRight;
        MarginBottom = marginBottom;
        MarginLeft = marginLeft;
        HasFixedMargins = hasFixedMargins;
    }
}
