using System.Collections.Generic;
using System.Linq;
using HyperText.Dom.Svg;
using HyperText.Fonts;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Pagination;
using HyperText.Layout.Svg;
using HyperText.Painting.Pages;

namespace HyperText.Painting.Svg;

// The SVG images of a page, with everything that only their drawing needs
internal sealed class SvgPaintScene : SvgScene
{
    public SkiaFontProvider Fonts => (SkiaFontProvider)Tree.Fonts;

    public SvgPatterns Patterns { get; }

    public RenderingLimits Limits { get; }

    public PaperColors Paper { get; }

    // The filters around the current place. A filter can display an element, but not one that uses
    // the same filter.
    public HashSet<SvgFilterElement> ActiveFilters { get; } = [];

    private SvgPaintScene(LayoutTree tree, RenderingLimits limits, PaperColors paper)
        : base(tree, limits.MaximumSvgShapeCount)
    {
        Limits = limits;
        Paper = paper;
        Patterns = new SvgPatterns(this);
    }

    private SvgPaintScene(LayoutTree tree, SvgPaintScene page)
        : base(tree, page)
    {
        Limits = page.Limits;
        Paper = page.Paper;
        Patterns = new SvgPatterns(this);
    }

    // The fragment is the result of the layout for the whole page.
    public static SvgPaintScene Create(LayoutTree tree, BoxFragment page, RenderingLimits limits)
    {
        var scene = new SvgPaintScene(tree, limits, PaperColors.Screen);
        scene.AddPages([page]);
        return scene;
    }

    // The same for a document in several printed pages
    public static SvgPaintScene Create(LayoutTree tree, PageSequence sequence, RenderingLimits limits, PaperColors paper)
    {
        var scene = new SvgPaintScene(tree, limits, paper);
        scene.AddPages([.. sequence.Pages.Select(static page => page.Content)]);
        return scene;
    }

    public override SvgPaintScene CreateScene(LayoutTree tree)
    {
        return new SvgPaintScene(tree, this);
    }
}
