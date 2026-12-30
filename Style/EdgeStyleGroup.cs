namespace HyperText.Style;

internal sealed partial class EdgeStyleGroup
{
    // Whether the margin comes from the default style sheet. In old documents, such a margin disappears at the start and at the
    // end of a cell or of the page.
    public bool HasQuirkyMarginTop { get; set; }

    public bool HasQuirkyMarginRight { get; set; }

    public bool HasQuirkyMarginBottom { get; set; }

    public bool HasQuirkyMarginLeft { get; set; }
}
