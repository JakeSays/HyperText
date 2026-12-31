using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Svg;

namespace HyperText.Layout.Pages;

// The result of the layout of a whole document
internal sealed class LaidOutPage
{
    // The boxes before the layout
    public LayoutTree Tree { get; }

    // The box of the window, with all others inside of it
    public BoxFragment Root { get; }

    // The SVG images of the page
    public SvgScene Shapes { get; }

    public LaidOutPage(LayoutTree tree, BoxFragment root, SvgScene shapes)
    {
        Tree = tree;
        Root = root;
        Shapes = shapes;
    }
}
