using Std.Html.Parsing;
using Xunit;

namespace Std.Html.Layout.Tests;

// Elements in which nothing has changed keep their boxes. Everything outside that has an influence on them has to end this.
public sealed class TreeUpdateTests
{
    [Fact]
    public void UnchangedElementKeepsItsBoxAndResult()
    {
        using var page = new UpdatedPage("<div><p id=first>one</p><p id=second>two</p></div>");
        var first = page.GetBox("first");
        var second = page.GetBox("second");
        var result = first.LastResult!.Fragment;
        page.GetElement("second").InnerHtml = "changed";
        page.Update();
        Assert.Same(first, page.GetBox("first"));
        Assert.Same(result, first.LastResult!.Fragment);
        Assert.NotSame(second, page.GetBox("second"));
        page.Check();
    }

    [Fact]
    public void BoxBelowChangeKeepsItsContent()
    {
        using var page = new UpdatedPage("<p id=first>one</p><p id=second>two</p>");
        var second = page.GetBox("second");
        var lines = second.LastResult!.Box.Lines;
        page.GetElement("first").InnerHtml = "one<br>more";
        page.Update();
        Assert.Same(second, page.GetBox("second"));
        Assert.True(lines == second.LastResult!.Box.Lines);
        page.Check();
    }

    [Fact]
    public void MovedElementLeavesItsOldPlace()
    {
        using var page = new UpdatedPage("<ul><li id=first>one<li id=second>two</ul><div id=target></div>");
        page.GetElement("target").AppendChild(page.GetElement("first"));
        page.Update();
        page.Check();
    }

    [Fact]
    public void ChangedStyleSheetReachesAllBoxes()
    {
        using var page = new UpdatedPage("<p id=first>one</p><style id=sheet></style>");
        page.GetElement("sheet").TextContent = "p { padding: 5px }";
        page.Update();
        page.Check();
    }

    [Theory]
    // The numbers of the following items
    [InlineData("<ol><div id=x></div><li>a<li>b</ol>", "<li>new")]
    [InlineData("<ol><li>a<div id=x></div><div><li>b</div><li value=7>c<li>d</ol>", "<li>new")]
    [InlineData("<ol reversed><li>a<div id=x><li>b</div><li>c</ol>", "")]
    // The quotation marks after an open one
    [InlineData("<p id=x></p><p><q>a <q>b</q></q></p>", "<b class=open></b>")]
    [InlineData("<p id=x><q>a</q></p><p>b</p><p><q>c</q></p>", "<b class=open></b>")]
    // The numbers of counters, which any element before can change
    [InlineData("<p id=x></p><p class=number>a</p><p class=number>b</p>", "<b class=count></b>")]
    [InlineData("<p class=count></p><p>a</p><p id=x></p>", "<b class=number></b>")]
    // A block in an inline element
    [InlineData("<div>text <span id=x>a</span> text</div>", "a<div>b</div>c")]
    [InlineData("<div>text <span>a <b id=x>a<div>b</div>c</b> d</span> text</div>", "a")]
    // Margins that collapse with those of the neighbors
    [InlineData("<p id=x>a</p><div><div style=\"margin: 20px 0\"><div contenteditable></div></div></div><p>b</p>", "a<p style=\"margin: 40px\">c</p>")]
    [InlineData("<div id=x></div><div style=\"margin-top: 30px\"></div><p>b</p>", "a")]
    // Floating boxes that are also beside the following blocks
    [InlineData("<div id=x></div><p>some text beside the box</p><p>more text beside the box and below</p>", "<div style=\"float: left; width: 50px; height: 35px\"></div>")]
    [InlineData("<div id=x><div style=\"float: right; width: 50px; height: 35px\"></div></div><div><div style=\"clear: both\"></div></div><p>text</p>", "")]
    [InlineData("<div style=\"float: left; width: 50px; height: 35px\"></div><div id=x></div><div><div style=\"clear: left\"></div></div>text", "a<br>b")]
    // Boxes with the height of their neighbors
    [InlineData("<div style=\"display: flex\"><fieldset>a</fieldset><div id=x>b</div></div>", "b<br>c<br>d<br>e")]
    [InlineData("<table><tr><td id=x>a<td style=\"vertical-align: middle\">b<tr><td>c<td>d</table>", "longer text<br>and more")]
    // Absolute boxes that relate to a box outside of the element
    [InlineData("<div style=\"position: relative\"><p id=x>a</p><p><b style=\"position: absolute; bottom: 0\">b</b></p></div>", "a<br>b")]
    [InlineData("<details open><summary>a</summary><p id=x>b</p></details>", "<i>c</i>")]
    public void ChangedContentIsLikeNewPage(string markup, string newContent)
    {
        const string StyleSheet = ".open::before { content: open-quote } .count { counter-increment: n } .number::before { content: counter(n) }";
        using var page = new UpdatedPage(markup, StyleSheet);
        var oldContent = page.GetElement("x").InnerHtml;
        page.GetElement("x").InnerHtml = newContent;
        page.Update();
        page.Check();

        // The way back can meet other conditions.
        page.GetElement("x").InnerHtml = oldContent;
        page.Update();
        page.Check();
    }

    [Theory]
    [InlineData("<fieldset><legend id=x>a</legend><legend>b</legend>c</fieldset>")]
    [InlineData("<ol><li>a<li id=x>b<li>c</ol>")]
    [InlineData("<div>text <span><div id=x>block</div></span> text</div>")]
    [InlineData("<div>text <p id=x>block</p> text</div>")]
    [InlineData("<div style=\"display: flex\"><div>a</div><div id=x>b<br>c</div><div>d</div></div>")]
    public void RemovedElementIsLikeNewPage(string markup)
    {
        using var page = new UpdatedPage(markup);
        page.GetElement("x").Remove();
        page.Update();
        page.Check();
    }

    [Theory]
    [InlineData("<p>some words that need several lines in a small window</p>")]
    [InlineData("<div style=\"writing-mode: vertical-rl\">vertical text that has the height of the window as its limit</div>")]
    [InlineData("<table width=\"50%\"><tr><td>some text<td>other text</table>")]
    [InlineData("<div style=\"display: grid; align-items: baseline\"><div style=\"height: 50%\"><b style=\"display: inline-block; height: stretch\">some words</b></div>some more words</div>")]
    [InlineData("<div style=\"display: grid; grid-template-columns: repeat(auto-fill, minmax(90px, 1fr))\"><p>a</p><p>b</p><p>c</p><p>d</p></div>")]
    [InlineData("<div style=\"display: grid; grid-template-columns: 1fr 2fr\"><div style=\"display: grid; grid-column: span 2; grid-template-columns: subgrid\"><p>some words</p><p>more words</p></div></div>")]
    [InlineData("<table><td><div style=\"display: inline-flex\"><i>some</i><div style=\"flex-shrink: 0; margin: 5%\">more<br>words</div></div><td>other words that fill the table</table>")]
    [InlineData("<table><td><div style=\"display: inline-block; writing-mode: vertical-lr; padding: 10%\">vertical</div><td>other words that fill the table</table>")]
    [InlineData("<table height=50><td height=30>text <b style=\"display: inline-block; writing-mode: vertical-lr\">some words that are vertical</b><td>other words</table>")]
    public void NewWidthIsLikeNewPage(string markup)
    {
        using var page = new UpdatedPage(markup);
        page.ChangeWidth(200);
        page.Check();
        page.ChangeWidth(600);
        page.Check();
    }

    [Theory]
    [InlineData("<img src=a.png>", false)]
    [InlineData("<img srcset=\"a.png 100w, b.png 500w\">", true)]
    [InlineData("<picture><source media=\"(max-width: 300px)\" srcset=a.png><img src=b.png></picture>", true)]
    public void ImagesForWindowNeedUpdate(string markup, bool isAdaptive)
    {
        using var page = new UpdatedPage(markup);
        Assert.Equal(isAdaptive, page.Tree.InvalidateAdaptiveImages());
    }

    [Fact]
    public void RemovedNodesDoNotKeepTheirLayout()
    {
        using var page = new UpdatedPage("<p id=x>text</p><p>other</p>");
        var element = page.GetElement("x");
        element.Remove();
        page.Update();
        Assert.Null(element.RenderingData);
        Assert.Null(element.FirstChild!.RenderingData);
    }
}
