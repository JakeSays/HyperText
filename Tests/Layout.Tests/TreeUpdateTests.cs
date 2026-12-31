using HyperText.Layout.Boxes;
using HyperText.Parsing;
using Xunit;

namespace HyperText.Layout.Tests;

// Elements in which nothing has changed keep their boxes. Everything outside that has an influence
// on them has to end this.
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

    // The only column of the table is hidden, so the table always has the same width. Its row still
    // becomes higher in a narrow container.
    [Fact]
    public void HiddenColumnFollowsContainer()
    {
        using var page = new UpdatedPage(
            "<div style=\"width: min-content\"><div id=x style=\"width: 300px\"></div><table><col style=\"visibility: collapse\"><td>aaaa aaaa aaaa</table></div>");
        page.GetElement("x").SetAttribute("style", "width: 60px");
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
    [InlineData("<p id=x style=\"contain: style\"></p><p><q>a <q>b</q></q></p>", "<b class=open></b>")]
    [InlineData("<p id=x></p><p style=\"contain: style\"><q>a <q>b</q></q></p>", "<b class=open></b>")]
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
    // The first letter and the first line, which can go to another element
    [InlineData("<div class=first><p id=x></p><p>text</p></div>", "a")]
    [InlineData("<div class=first><b id=x></b><i>text</i></div>", "a")]
    [InlineData("<div class=first><b id=x></b><div><p>text</p></div></div>", "a")]
    [InlineData("<div class=first><p>text <b id=x>a</b></p></div>", "bc<br>d")]
    [InlineData("<div class=first><div class=first id=x>text</div></div>", "")]
    [InlineData("<ul class=first style=\"list-style: inside\"><li><p id=x></p><p>text</p></ul>", "a")]
    // The number of lines that are still within the limit
    [InlineData("<div class=limited><p id=x>a</p><p>b<br>c</p><p>d</p></div>", "a<br>b")]
    [InlineData("<div class=limited>a<br>b<p id=x></p></div>", "c")]
    [InlineData("<div class=limited>a<br>b<br>c<p id=x></p><div style=\"border: 1px solid\"><p><i></i></p>d</div></div>", "e")]
    // A large first letter, which is also beside the next block
    [InlineData("<div class=large><b id=x></b>text<p>more</p></div>", "a")]
    [InlineData("<div class=large id=x>text</div><div>one</div><div style=\"clear: left\">two</div>", "a<br>b")]
    // The last line with content, which loses the space below it
    [InlineData("<div class=trimmed><p>a</p><p id=x>b</p></div>", "")]
    [InlineData("<div class=trimmed>a<br><b id=x><i style=\"display: block\">b</i></b></div>", "c")]
    // The margins of an item that lacks lines, which count before and after it
    [InlineData("<div id=x style=\"border: 1px solid\"></div><ul><li><p></p></ul>text", "a<ul><li><p></p></ul>")]
    public void ChangedContentIsLikeNewPage(string markup, string newContent)
    {
        const string StyleSheet = ".open::before { content: open-quote } .count { counter-increment: n } .number::before { content: counter(n) }"
            + ".first::first-letter { float: left; font-size: 30px } .first::first-line { letter-spacing: 2px }"
            + ".limited { display: -webkit-box; -webkit-box-orient: vertical; -webkit-line-clamp: 2 }"
            + ".large::first-letter { initial-letter: 3 } .trimmed { line-height: 40px; text-box: trim-both cap alphabetic }";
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

    // A box from the last tree gets a block as its container instead of a flexbox.
    [Fact]
    public void BoxForgetsItsContainer()
    {
        using var page = new UpdatedPage("<div style=\"display: flex\"><div id=x style=\"display: contents\"><p>text</p></div><div id=target></div></div>");
        page.GetElement("target").AppendChild(page.GetElement("x"));
        page.Update();
        page.Check();
        Assert.False(page.GetBox("target").Children[0] is LayoutBox { CreatesFormattingContext: true });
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
    [InlineData("<div style=\"columns: 80px\"><p>some words that need several lines</p><h1 style=\"column-span: all\">title</h1><p>more words</p></div>")]
    [InlineData("<div style=\"columns: 3; column-fill: auto; height: 30px\"><div style=\"position: relative\">some words that need several lines <b style=\"position: absolute; bottom: 0\">b</b></div></div>")]
    [InlineData("<div style=\"display: flex\"><div style=\"columns: 2; column-fill: auto\">some words</div><div>words that define the height</div></div>")]
    [InlineData("<table><td style=\"columns: 2; column-fill: auto; height: 30px\">some words<td>words that define the height<tr><td rowspan=0>more words</table>")]
    public void NewWidthIsLikeNewPage(string markup)
    {
        using var page = new UpdatedPage(markup);
        page.ChangeWidth(200);
        page.Check();
        page.ChangeWidth(600);
        page.Check();
    }

    // In old documents, percentages can relate to the height of the window.
    [Theory]
    [InlineData("some words before the image<img style=\"min-height: 100%\">")]
    [InlineData("a<div style=\"min-height: 100%\"></div>")]
    [InlineData("<div style=\"display: grid; min-height: 100%\"><img style=\"height: 50%\"></div>")]
    public void NewWidthOfOldDocumentIsLikeNewPage(string markup)
    {
        using var page = new UpdatedPage(markup, "body { columns: 3 }", documentType: "");
        page.ChangeWidth(200);
        page.Check();

        // Only the anonymous boxes are new now.
        page.Tree.Update(TestContext.Current.CancellationToken);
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
