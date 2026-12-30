using System;
using System.Linq;
using System.Threading;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Parsing;
using HyperText.Style;
using HyperText.Style.Environment;
using Xunit;

namespace HyperText.Layout.Tests;

// The host can stop the work on a long message at any time.
public sealed class CancellationTests
{
    [Fact]
    public void TreeStopsAfterCancellation()
    {
        using var styles = CreateStyles();
        Assert.ThrowsAny<OperationCanceledException>(() => new LayoutTree(styles, new AhemFontProvider(), new ImageProvider(), new CancellationToken(true)));
    }

    [Fact]
    public void LayoutStopsAfterCancellation()
    {
        using var styles = CreateStyles();
        var tree = new LayoutTree(styles, new AhemFontProvider(), new ImageProvider(), TestContext.Current.CancellationToken);
        var size = new PhysicalSize(LayoutUnit.FromPixels(800), LayoutUnit.FromPixels(600));
        Assert.ThrowsAny<OperationCanceledException>(() => tree.Layout(size, new CancellationToken(true)));

        // The same tree is still usable.
        Assert.Equal(300, tree.Layout(size, TestContext.Current.CancellationToken).Children[0].Fragment.Size.Height.ToNearestInteger());
    }

    private static StyleEngine CreateStyles()
    {
        // More than the number of boxes between two checks
        const int Count = 300;
        var html = "<!DOCTYPE html><style>body { margin: 0 } p { margin: 0; height: 1px }</style>" + string.Concat(Enumerable.Repeat("<p></p>", Count));
        var document = new HtmlParser(new HtmlParserOptions()).ParseDocument(html, TestContext.Current.CancellationToken).Document;
        var styles = new StyleEngine(document, new StyleEnvironment(new MediaEnvironment()));
        styles.Update(TestContext.Current.CancellationToken);
        return styles;
    }
}
