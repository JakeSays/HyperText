using System;
using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Parsing;
using HyperText.Style;
using HyperText.Style.Environment;
using Xunit;

namespace HyperText.Layout.Tests;

// A page that keeps its boxes when the document changes, as in an editor. Each letter of the font
// is a square of 10 pixels.
internal sealed class UpdatedPage : IDisposable
{
    private readonly StyleEngine _styles;
    private int _width;

    public Document Document { get; }

    public StyleEngine Styles => _styles;

    public LayoutTree Tree { get; }

    public BoxFragment Fragment { get; private set; }

    public UpdatedPage(string markup, string styleSheet = "", int width = 400, string documentType = "<!DOCTYPE html>")
    {
        var page = $"{documentType}<style>body {{ font: 10px Ahem; margin: 8px }}{styleSheet}</style><body>{markup}";
        Document = new HtmlParser(new HtmlParserOptions()).ParseDocument(page, TestContext.Current.CancellationToken).Document;
        _styles = new StyleEngine(Document, new StyleEnvironment(new MediaEnvironment()));
        _styles.Update(TestContext.Current.CancellationToken);
        Tree = new LayoutTree(_styles, new AhemFontProvider(), new ImageProvider(), TestContext.Current.CancellationToken, keepsBoxes: true);
        _width = width;
        Fragment = Layout(Tree);
    }

    public void Dispose()
    {
        _styles.Dispose();
    }

    public Element GetElement(string id)
    {
        return Document.FindById(id) ?? throw new ArgumentException($"The page does not contain an element \"{id}\".", nameof(id));
    }

    public LayoutBox GetBox(string id)
    {
        return FindBox(Tree.Root, GetElement(id)) ?? throw new ArgumentException($"The element \"{id}\" does not have a box.", nameof(id));
    }

    // Lays out the page after a change.
    public void Update()
    {
        _styles.Update(TestContext.Current.CancellationToken);
        Tree.Update(TestContext.Current.CancellationToken);
        Fragment = Layout(Tree);
    }

    public void ChangeWidth(int width)
    {
        _width = width;
        Fragment = Layout(Tree);
    }

    // The updated page has to look exactly like a new one.
    public void Check()
    {
        var newTree = new LayoutTree(_styles, new AhemFontProvider(), new ImageProvider(), TestContext.Current.CancellationToken);
        var expected = new PageDescription(newTree, Layout(newTree));
        var actual = new PageDescription(Tree, Fragment);
        Assert.Equal(expected.Lines, actual.Lines);
    }

    private BoxFragment Layout(LayoutTree tree)
    {
        const int Height = 300;
        return tree.Layout(new PhysicalSize(LayoutUnit.FromPixels(_width), LayoutUnit.FromPixels(Height)), TestContext.Current.CancellationToken);
    }

    private static LayoutBox? FindBox(LayoutNode node, Element element)
    {
        if (node is LayoutBox box && box.Source == element)
        {
            return box;
        }

        if (node is LayoutContainer container)
        {
            foreach (var child in container.Children)
            {
                if (FindBox(child, element) is { } result)
                {
                    return result;
                }
            }
        }

        return null;
    }
}
