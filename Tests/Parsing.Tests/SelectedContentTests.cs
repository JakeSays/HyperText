using System.Linq;
using System.Threading;
using HyperText.Dom;
using Xunit;

namespace HyperText.Parsing.Tests;

public sealed class SelectedContentTests
{
    private const string Unchanged = "| \"old\"";

    [Theory]
    [InlineData("<select>", "<option>a<option>b", "| \"a\"")]
    [InlineData("<select>", "<option>a<option selected>b<option selected>c", "| \"c\"")]
    [InlineData("<select>", "<option disabled>a<option>b", "| \"b\"")]
    [InlineData("<select>", "<optgroup disabled><option>a</optgroup><option>b", "| \"b\"")]
    [InlineData("<select>", "<option>a<option disabled selected>b", "| \"b\"")]
    [InlineData("<select>", "<option><b id=x>a</b><!--c-->d", "| <b>\n|   id=\"x\"\n|   \"a\"\n| <!-- c -->\n| \"d\"")]
    [InlineData("<select>", "<div><option>a</div>", "| \"a\"")]
    [InlineData("<select>", "<option>", "")]
    [InlineData("<select>", "", Unchanged)]
    [InlineData("<select>", "<option disabled>a", Unchanged)]
    [InlineData("<select multiple>", "<option selected>a", Unchanged)]
    [InlineData("<select size=1>", "<option>a", "| \"a\"")]
    [InlineData("<select size=4>", "<option>a", Unchanged)]
    [InlineData("<select size=4>", "<option>a<option selected>b", "| \"b\"")]
    public void TheSelectedOptionIsCopied(string start, string options, string expected)
    {
        var markup = $"{start}<button><selectedcontent>old</selectedcontent></button>{options}</select>";
        var fragment = ParseFragment(markup);
        var selectedContent = FindSelectedContent(fragment);
        Assert.Equal(expected, TreeLog.Describe(selectedContent));
        TreeCheck.Run(fragment);
    }

    [Theory]
    [InlineData("<selectedcontent>old</selectedcontent><option>a")]
    [InlineData("<select><option><selectedcontent>old</selectedcontent></select>")]
    public void OutsideOfAControlNothingIsCopied(string markup)
    {
        var selectedContent = FindSelectedContent(ParseFragment(markup));
        Assert.Equal(Unchanged, TreeLog.Describe(selectedContent));
    }

    [Fact]
    public void TheContentsOfATemplateAreCopied()
    {
        const string Markup = "<select><button><selectedcontent></selectedcontent></button><option><template>a<i>b</i></template></select>";
        const string Expected = """
            | <template>
            |   content
            |     "a"
            |     <i>
            |       "b"
            """;
        var fragment = ParseFragment(Markup);
        Assert.Equal(Expected, TreeLog.Describe(FindSelectedContent(fragment)));
        TreeCheck.Run(fragment);
    }

    // The copies count too. Otherwise, a short message could multiply a long option thousands of
    // times.
    [Fact]
    public void CopiesStopAtTheNodeLimit()
    {
        const int MaximumNodeCount = 2_000;
        const int RepetitionCount = 500;
        var copies = string.Concat(Enumerable.Repeat("<selectedcontent></selectedcontent>", RepetitionCount));
        var content = string.Concat(Enumerable.Repeat("<i>x</i>", RepetitionCount));
        var parser = new HtmlParser(new HtmlParserOptions(MaximumNodeCount, int.MaxValue));
        var result = parser.ParseDocument($"<select><button>{copies}</button><option>{content}", CancellationToken.None);
        Assert.Equal(HtmlParseOutcome.NodeLimitReached, result.Outcome);
        Assert.InRange(TreeSearch.CountNodes(result.Document), 1, MaximumNodeCount);
        TreeCheck.Run(result.Document);
    }

    private static DocumentFragment ParseFragment(string markup)
    {
        var context = new Document().CreateElement(HtmlTag.Div);
        var parser = new HtmlParser(new HtmlParserOptions());
        return parser.ParseFragment(markup, context, CancellationToken.None).Fragment;
    }

    private static Element FindSelectedContent(DocumentFragment fragment)
    {
        return TreeSearch.FindAll(fragment, HtmlTag.Selectedcontent).First();
    }
}
