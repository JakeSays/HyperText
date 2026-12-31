using HyperText.Layout.Geometry;
using HyperText.Style.Pagination;

namespace HyperText.Layout.Pagination;

// The settings of the host for the pages. All sizes are in CSS pixels, 96 for an inch.
internal sealed class PaperSettings
{
    // Chrome has the same value.
    public const float DefaultMaximumShrinkFactor = 1.5f;

    // A single element with a huge height or a tiny page is enough for millions of pages.
    public const int DefaultMaximumPageCount = 1000;

    // The size of the paper and its margins
    public PageDefaults Defaults { get; }

    // The edge of the paper that the printer cannot print on
    public LayoutUnit UnprintableMargin { get; }

    // Whether a page has the size from the "@page" rules. Otherwise, it shrinks until it fits on
    // the paper.
    public bool UsesCssPageSize { get; }

    // Makes the content larger or smaller, but not the margins.
    public float Scale { get; }

    // How much the content can shrink if it is wider than the page.
    public float MaximumShrinkFactor { get; }

    public int MaximumPageCount { get; }

    public PhysicalSize PaperSize => new(LayoutUnit.Round(Defaults.Width), LayoutUnit.Round(Defaults.Height));

    public PaperSettings(
        PageDefaults defaults,
        float unprintableMargin = 0,
        bool usesCssPageSize = false,
        float scale = 1,
        float maximumShrinkFactor = DefaultMaximumShrinkFactor,
        int maximumPageCount = DefaultMaximumPageCount)
    {
        Defaults = defaults;
        UnprintableMargin = LayoutUnit.FromPixels(unprintableMargin);
        UsesCssPageSize = usesCssPageSize;
        Scale = scale;
        MaximumShrinkFactor = maximumShrinkFactor;
        MaximumPageCount = maximumPageCount;
    }
}
