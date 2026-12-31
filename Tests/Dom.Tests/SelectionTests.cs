using HyperText.Dom.Forms;
using HyperText.Dom.Selection;
using Xunit;

namespace HyperText.Dom.Tests;

public sealed class SelectionTests
{
    private readonly Page _page = new("<p id=a>abc</p><p id=b>def</p><p id=c></p>");

    private DomSelection Selection => _page.Document.Selection;

    private Text First => (Text)_page.FindElement("a").FirstChild!;

    private Text Second => (Text)_page.FindElement("b").FirstChild!;

    [Fact]
    public void ThereIsNoSelectionFirst()
    {
        Assert.Null(Selection.Anchor);
        Assert.Null(Selection.Focus);
        Assert.True(Selection.IsCollapsed);
        Assert.Equal(0, Selection.RangeCount);
        Assert.Equal(SelectionKind.None, Selection.Kind);
        Assert.Equal(SelectionDirection.None, Selection.Direction);
        Assert.Equal("", Selection.ToString());
        Assert.Throws<DomException>(() => Selection.GetRangeAt(0));
        Assert.Throws<DomException>(Selection.CollapseToStart);
        Assert.Throws<DomException>(Selection.CollapseToEnd);
        Assert.Throws<DomException>(() => Selection.Extend(First));
        Assert.Empty(Selection.GetComposedRanges());
        Selection.DeleteFromDocument();
    }

    [Fact]
    public void TheFocusCanBeInFrontOfTheAnchor()
    {
        Selection.SetBaseAndExtent(Second, 1, First, 2);
        Assert.Equal(new DomPosition(Second, 1), Selection.Anchor);
        Assert.Equal(new DomPosition(First, 2), Selection.Focus);
        Assert.Equal(SelectionDirection.Backward, Selection.Direction);
        Assert.Equal(SelectionKind.Range, Selection.Kind);
        Assert.Equal("cd", Selection.ToString());
        Assert.Equal(new DomPosition(First, 2), Selection.GetRangeAt(0).Start);
        Selection.Extend(Second, 3);
        Assert.Equal(SelectionDirection.Forward, Selection.Direction);
        Assert.Equal("ef", Selection.ToString());
        Selection.CollapseToStart();
        Assert.Equal(new DomPosition(Second, 1), Selection.Focus);
        Assert.Equal(SelectionKind.Caret, Selection.Kind);
    }

    [Fact]
    public void TheCursorCanMove()
    {
        Selection.Collapse(First, 1);
        Assert.True(Selection.IsCollapsed);
        Assert.Equal(1, Selection.RangeCount);
        Assert.Throws<DomException>(() => Selection.Collapse(First, 4));
        Selection.SelectAllChildren(_page.FindElement("a"));
        Assert.Equal("abc", Selection.ToString());
        Selection.CollapseToEnd();
        Assert.Equal(new DomPosition(_page.FindElement("a"), 1), Selection.Focus);
        Selection.SelectAllChildren(First);
        Assert.Equal(new DomPosition(First, 0), Selection.Focus);
        Selection.SetPosition(null);
        Assert.Equal(0, Selection.RangeCount);

        // A node of another document does not count.
        Selection.Collapse(new Document().CreateText("a"));
        Selection.SetBaseAndExtent(First, 0, new Document().CreateText("a"), 0);
        Assert.Equal(0, Selection.RangeCount);
    }

    [Fact]
    public void ARangeStaysConnected()
    {
        var range = _page.Document.CreateRange();
        range.SelectContents(First);
        Selection.AddRange(range);
        Assert.Same(range, Selection.GetRangeAt(0));
        range.SetStart(First, 2);
        Assert.Equal("c", Selection.ToString());

        // There is only one range at a time.
        Selection.AddRange(_page.Document.CreateRange());
        Assert.Same(range, Selection.GetRangeAt(0));
        Assert.Throws<DomException>(() => Selection.RemoveRange(_page.Document.CreateRange()));
        Assert.Throws<DomException>(() => Selection.GetRangeAt(1));
        Selection.Collapse(Second);
        Assert.Equal(new DomPosition(First, 2), range.Start);
        Assert.NotSame(range, Selection.GetRangeAt(0));
        Selection.RemoveRange(Selection.GetRangeAt(0));
        Assert.Equal(0, Selection.RangeCount);
    }

    [Fact]
    public void ARangeOfAnotherTreeCannotBeSelected()
    {
        var range = _page.Document.CreateRange();
        range.SelectContents(_page.Document.CreateText("a"));
        Selection.AddRange(range);
        Assert.Equal(0, Selection.RangeCount);
        range.SelectContents(First);
        Selection.AddRange(range);
        Assert.Equal(1, Selection.RangeCount);
        range.SelectContents(new Document().CreateText("a"));
        Assert.Equal(0, Selection.RangeCount);
    }

    [Fact]
    public void TheSelectionFollowsTheTree()
    {
        Selection.SetBaseAndExtent(First, 1, Second, 2);
        First.InsertText(0, "xy");
        Assert.Equal(new DomPosition(First, 3), Selection.Anchor);
        _page.FindElement("a").Remove();
        Assert.Equal(new DomPosition(_page.Document.Body!, 0), Selection.Anchor);
        Assert.Equal("de", Selection.ToString());
        Selection.DeleteFromDocument();
        Assert.Equal("f", _page.FindElement("b").TextContent);
        Assert.True(Selection.IsCollapsed);
    }

    [Fact]
    public void EachChangeCausesOneEvent()
    {
        _page.Record("selectionchange");
        Selection.Collapse(First, 1);
        Selection.Extend(First, 2);
        Assert.Equal("selectionchange", _page.FlushEvents());
        First.InsertText(0, "x");
        Assert.Equal("selectionchange", _page.FlushEvents());
        Second.InsertText(0, "x");
        Assert.Equal("", _page.FlushEvents());
        Selection.GetRangeAt(0).Collapse(true);
        Assert.Equal("selectionchange", _page.FlushEvents());
        Selection.Empty();
        Selection.Empty();
        Assert.Equal("selectionchange", _page.FlushEvents());
    }

    [Fact]
    public void ANodeCanBeSelected()
    {
        Selection.SetBaseAndExtent(First, 1, _page.FindElement("b"), 1);
        Assert.False(Selection.ContainsNode(First));
        Assert.True(Selection.ContainsNode(First, true));
        Assert.True(Selection.ContainsNode(Second));
        Assert.True(Selection.ContainsNode(_page.FindElement("b")));
        Assert.False(Selection.ContainsNode(_page.FindElement("c"), true));
        Assert.False(Selection.ContainsNode(_page.Document.CreateText("a"), true));
    }

    // The two ends can be in different trees of the same document.
    [Fact]
    public void AnEndCanBeInsideOfAShadowTree()
    {
        var page = new Page("<p id=a>abc</p><div id=x><template shadowrootmode=open><i>def</i></template></div><p id=b>ghi</p>");
        var root = page.FindElement().ShadowRoot!;
        var before = page.FindElement("a").FirstChild!;
        var inside = root.FirstChild!.FirstChild!;
        var selection = page.Document.Selection;
        selection.SetBaseAndExtent(inside, 1, before, 2);
        Assert.Equal(SelectionDirection.Backward, selection.Direction);
        Assert.Equal(new DomPosition(inside, 1), selection.Anchor);
        Assert.Equal(new DomPosition(before, 2), selection.Focus);
        Assert.False(selection.IsCollapsed);

        // If the caller does not pass the shadow root, the result only shows that the end is
        // somewhere in the host.
        var hidden = Assert.Single(selection.GetComposedRanges());
        Assert.Equal(new DomPosition(before, 2), hidden.Start);
        Assert.Equal(new DomPosition(page.Document.Body!, 2), hidden.End);
        var options = new GetComposedRangesOptions
        {
            ShadowRoots = [root],
        };
        Assert.Equal(new DomPosition(inside, 1), Assert.Single(selection.GetComposedRanges(options)).End);

        selection.SetBaseAndExtent(inside, 1, page.FindElement("b").FirstChild!, 2);
        Assert.Equal(SelectionDirection.Forward, selection.Direction);
        selection.SetBaseAndExtent(inside, 0, inside, 2);
        Assert.Equal("de", selection.ToString());
        selection.Collapse(before, 1);
        Assert.Equal(new DomPosition(before, 1), selection.Focus);
    }
}
