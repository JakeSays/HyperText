using System;
using System.Linq;
using HyperText.Dom;
using HyperText.Painting.Display;
using HyperText.Painting.Tests.Boxes;
using Xunit;

namespace HyperText.Painting.Tests.Recoloring;

// The lists of unchanged blocks keep their dark colors, which depend on what is behind them.
public sealed class UpdatedDarkPageTests
{
    // The painter only stores the lists of boxes that have many neighbors.
    private const int RowCount = 24;

    private static readonly string[] Styles =
    [
        "", "background: white", "background: #ffd700", "background: #112233; color: white", "background: rgba(0, 0, 0, 0.1)", "color: blue", "color: #ddd",
        "background: linear-gradient(white, #ccc)", "height: 20px", "margin-top: -5px", "border: 1px solid black", "overflow: hidden; height: 4px",
        "transform: translate(20px, 3px)", "box-shadow: 0 2px 4px black", "width: 60px; background: lime", "position: relative; top: 7px; background: #eee",
        "opacity: 0.5", "mix-blend-mode: multiply",
    ];

    [Fact]
    public void UnchangedBlocksKeepTheirLists()
    {
        using var page = new DrawnPage(CreateRows(), isDark: true);
        var previous = GetLists(page);

        page.GetElement("r3").FirstChild!.TextContent = "other";
        page.Draw();

        var current = GetLists(page);
        Assert.True(current.Length >= RowCount, "The page does not contain any stored lists.");
        Assert.Single(current.Except(previous));
        Assert.True(page.LooksLikeNewPage());
    }

    // The colors of unchanged blocks depend on the color behind them.
    [Fact]
    public void BlocksFollowTheirBackground()
    {
        using var page = new DrawnPage($"<div id=t>{CreateRows()}</div>", isDark: true);
        page.GetElement("t").SetAttribute("style", "background: #112233");
        page.Draw();
        Assert.True(page.LooksLikeNewPage());
    }

    [Fact]
    public void UpdatedPagesAreLikeNewOnes()
    {
        const int PageCount = 12;
        const int StepCount = 12;
        for (var seed = 0; seed < PageCount; seed++)
        {
            var random = new Random(seed);
            using var page = new DrawnPage($"<div id=r{RowCount}>{CreateRows()}</div>{CreateRows().Replace("id=", "class=", StringComparison.Ordinal)}", isDark: true);
            for (var i = 0; i < StepCount; i++)
            {
                var row = random.Next(RowCount + 1);
                var style = Styles[random.Next(Styles.Length)];
                page.GetElement($"r{row}").SetAttribute(HtmlAttribute.Style, style);
                page.Draw();
                Assert.NotEmpty(GetLists(page));
                Assert.True(page.LooksLikeNewPage(), $"Page {seed}, step {i}: row {row} has the style \"{style}\".");
            }
        }
    }

    private static string CreateRows()
    {
        return string.Concat(Enumerable.Range(0, RowCount).Select(static index => $"<div id=r{index}>row <b>{index}</b></div>"));
    }

    private static DisplayList[] GetLists(DrawnPage page)
    {
        return [.. page.Page.DisplayList.Entries.OfType<StoredStep>().Select(static step => step.List)];
    }
}
