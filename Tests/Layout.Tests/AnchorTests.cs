using HyperText.Layout.Geometry;
using Xunit;

namespace HyperText.Layout.Tests;

public sealed class AnchorTests
{
    private const string StyleSheet = """
        #anchor { position: absolute; left: 100px; top: 20px; width: 50px; height: 20px; anchor-name: --a }
        #box { position: absolute; position-anchor: --a; width: 30px; height: 40px }
        """;

    [Fact]
    public void PlacesAreThoseOfChrome()
    {
        ElementPlaces.CheckFile("Anchors.txt");
    }

    [Fact]
    public void BoxFollowsItsAnchor()
    {
        using var page = new UpdatedPage("<div id=anchor></div><div id=box></div>", StyleSheet + "#box { position-area: right }");
        Assert.Equal((150, 10), FindPlace(page));
        page.GetElement("anchor").SetAttribute("style", "left: 200px");
        page.Update();
        page.Check();
        Assert.Equal((250, 10), FindPlace(page));
    }

    [Fact]
    public void NameCanMoveToAnotherElement()
    {
        using var page = new UpdatedPage(
            "<div id=anchor></div><p id=other style='width: 20px; height: 20px'></p><div id=box></div>",
            StyleSheet + "#box { left: anchor(right, 3px); top: anchor(bottom, 4px) }");
        Assert.Equal((150, 40), FindPlace(page));
        page.GetElement("anchor").SetAttribute("style", "anchor-name: none");
        page.Update();
        page.Check();
        Assert.Equal((3, 4), FindPlace(page));
        page.GetElement("other").SetAttribute("style", "width: 20px; height: 20px; anchor-name: --a");
        page.Update();
        page.Check();
        Assert.Equal((28, 30), FindPlace(page));
    }

    [Fact]
    public void BoxStaysAtItsLastPosition()
    {
        using var page = new UpdatedPage(
            "<div id=anchor></div><div id=box></div>",
            StyleSheet + "#box { position-area: top; position-try-fallbacks: bottom }");
        Assert.Equal((110, 40), FindPlace(page));

        // Now, there is enough room in the first position as well.
        page.Tree.Positions.FinishFrame();
        page.GetElement("anchor").SetAttribute("style", "top: 100px");
        page.Update();
        Assert.Equal((110, 120), FindPlace(page));

        // But the box returns if it does not fit into the other one anymore.
        page.Tree.Positions.FinishFrame();
        page.GetElement("anchor").SetAttribute("style", "top: 270px");
        page.Update();
        Assert.Equal((110, 230), FindPlace(page));
    }

    [Fact]
    public void SeveralLayoutsForOneFrameHaveTheSameResult()
    {
        using var page = new UpdatedPage(
            "<div id=anchor></div><div id=box></div>",
            StyleSheet + "#box { position-area: top; position-try-fallbacks: bottom }");
        Assert.Equal((110, 40), FindPlace(page));
        page.GetElement("anchor").SetAttribute("style", "top: 100px");
        page.Update();
        Assert.Equal((110, 60), FindPlace(page));
    }

    [Fact]
    public void NumberOfPositionsIsLimited()
    {
        const string Rules = "#box { position-area: top; position-try-fallbacks: flip-inline, top left, bottom }";
        using var page = new UpdatedPage("<div id=anchor></div><div id=box></div>", StyleSheet + Rules);
        Assert.Equal((110, 40), FindPlace(page));
        page.Tree.MaximumPositionCount = 3;
        page.GetElement("box").SetAttribute("style", "width: 40px");
        page.Update();
        Assert.Equal((105, 0), FindPlace(page));
    }

    [Theory]
    [InlineData("position-area: right", false)]
    [InlineData("position-area: top; position-visibility: no-overflow", true)]
    [InlineData("position-area: top; position-visibility: no-overflow; position-try-fallbacks: bottom", false)]
    [InlineData("position-area: top; position-visibility: always", false)]
    [InlineData("position-anchor: --missing; position-area: right; position-visibility: anchor-valid", true)]
    [InlineData("position-anchor: --missing; position-visibility: anchor-valid", false)]
    [InlineData("position-anchor: --missing; left: anchor(right, 5px); position-visibility: anchor-valid", true)]
    [InlineData("position-anchor: --missing; left: anchor(--a right); position-visibility: anchor-valid", false)]
    [InlineData("position-anchor: --missing; position-area: right; position-visibility: always", false)]
    [InlineData("left: 1000px; position-visibility: no-overflow", true)]
    public void BoxIsHiddenWithoutItsPlace(string style, bool isHidden)
    {
        using var page = new UpdatedPage($"<div id=anchor></div><div id=box style='{style}'></div>", StyleSheet);
        Assert.Equal(isHidden, page.GetBox("box").Anchored is { IsHidden: true });
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("overflow: hidden", true)]
    [InlineData("overflow: hidden; height: 130px", false)]
    [InlineData("visibility: hidden", true)]
    [InlineData("content-visibility: hidden", false)]
    public void BoxIsHiddenWithItsAnchor(string style, bool isHidden)
    {
        const string Rules = "#box { position-area: right } #outer { height: 50px } #inner { height: 10px; width: 10px; margin-top: 100px; anchor-name: --a }";
        using var page = new UpdatedPage($"<div id=outer style='{style}'><div id=inner></div></div><div id=box></div>", StyleSheet + Rules);
        Assert.Equal(isHidden, page.GetBox("box").Anchored is { IsHidden: true });
    }

    private static (float Left, float Top) FindPlace(UpdatedPage page)
    {
        var box = page.GetBox("box");
        foreach (var child in page.Fragment.Children)
        {
            if (child.Fragment.Node == box)
            {
                return ToPixels(child.Offset);
            }
        }

        Assert.Fail("The box is not directly in the page.");
        return default;
    }

    private static (float Left, float Top) ToPixels(PhysicalOffset offset)
    {
        return (offset.Left.ToSingle(), offset.Top.ToSingle());
    }
}
