using System;
using System.Linq;
using System.Threading.Tasks;
using HyperText.Painting.Loading;
using HyperText.Painting.Printing;
using Xunit;

namespace HyperText.Painting.Tests.Printing;

// Messages that could keep the application busy. All of them have to end soon, even if a part of
// the message is missing.
public sealed class HostilePageTests
{
    private const int Depth = 400;

    // All boxes of a nested message are on every page, so a Debug build would need too much time
    // for the usual number of pages.
    private const int NestedPageCount = 250;
    private const int FlatPageCount = 1000;
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(20);

    [Theory]
    [InlineData("tiny page", "<style>@page { size: 1px }</style>", "<p>text</p>", 100)]
    [InlineData("tiny content area", "<style>@page { margin: 403px }</style>", "<p>text</p>", 100)]
    [InlineData("no content area", "<style>@page { margin: 10000px }</style>", "<p>text</p>", 100)]
    [InlineData("negative margins", "<style>@page { margin: -1e30px }</style>", "<p>text</p>", 100)]
    [InlineData("huge page", "<style>@page { size: 1e30px }</style>", "<p>text</p>", 100)]
    [InlineData("huge height", "", "<p style='height: 1e30px'>text</p>", 1)]
    [InlineData("huge margin", "", "<p style='margin: 1e30px 0'>text</p>", 100)]
    [InlineData("huge place", "", "<p style='position: absolute; top: 1e30px'>text</p>", 1)]
    [InlineData("negative place", "", "<p style='position: absolute; top: -1e30px'>text</p>", 100)]
    [InlineData("lines that belong together", "<style>p { orphans: 1000000; widows: 1000000 }</style>", "<p>a<br>b<br>c<br>d<br>e</p>", 2000)]
    [InlineData("many forced breaks", "<style>p { break-before: page }</style>", "<p>text</p>", 3000)]
    [InlineData("many kinds of pages", "<style>p:nth-child(even) { page: a } p { page: b }</style>", "<p>text</p>", 3000)]
    [InlineData("many absolute boxes", "<style>p { position: absolute; top: 50% }</style>", "<p>text</p>", 3000)]
    [InlineData("fixed boxes on many pages", "<style>p { position: fixed; break-before: page } b { display: block; height: 1000px }</style>", "<p>text</p><b></b>", 500)]
    [InlineData("rows in many pages", "<style>td { border: 1px solid; height: 200px; break-inside: avoid }</style><table>", "<tr><td>a<td rowspan=9>b", 3000)]
    public async Task FlatMessageEnds(string name, string start, string content, int count)
    {
        await Check(name, start + string.Concat(Enumerable.Repeat(content, count)), FlatPageCount);
    }

    [Theory]
    [InlineData("forced breaks", "<div style='break-before: page; break-after: page'>", "x")]
    [InlineData("avoided breaks", "<div style='break-inside: avoid; padding: 9px 0'>", "x")]
    [InlineData("repeated borders", "<div style='box-decoration-break: clone; border: 9px solid; padding: 9px 0'>", "<p style='height: 5000px'>")]
    [InlineData("tables", "<table><thead><tr><td>a<tbody><tr><td>", "<p style='height: 5000px'>")]
    [InlineData("tables with other heights", "<table height=100%><tr><td style='height: 50%'>", "<p style='height: 5000px'>")]
    [InlineData("rows with avoided breaks", "<table><tr style='break-inside: avoid'><td>a<br>", "<p style='height: 5000px'>")]
    [InlineData("flexboxes", "<div style='display: flex'><p>a</p><div>", "<p style='height: 5000px'>")]
    [InlineData("flexboxes in columns", "<div style='display: flex; flex-flow: column'><p>a</p><div>", "<p style='height: 5000px'>")]
    [InlineData("grids", "<div style='display: grid'><p>a</p><div>", "<p style='height: 5000px'>")]
    [InlineData("grids with fixed rows", "<div style='display: grid; grid-template: 1fr 100px / 1fr 1fr'><p>a</p><div>", "<p style='height: 5000px'>")]
    [InlineData("fieldsets", "<fieldset style='break-inside: avoid'><legend>a</legend>", "<p style='height: 5000px'>")]
    [InlineData("floats", "<div style='float: left; padding: 9px'>a", "<p style='height: 5000px'>")]
    [InlineData("absolute boxes", "<div style='position: absolute; top: 90%; height: 900px'>a", "<p style='height: 5000px'>")]
    [InlineData("inline blocks", "<div style='display: inline-block; padding: 9px'>a", "<p style='height: 5000px'>")]
    public async Task NestedMessageEnds(string name, string tags, string content)
    {
        await Check(name, string.Concat(Enumerable.Repeat(tags, Depth)) + content, NestedPageCount);
    }

    private static async Task Check(string name, string markup, int maximumPageCount)
    {
        var options = new PrintOptions { PaperSize = PaperSize.Letter, ShowPageNumbers = true };
        var limits = new RenderingLimits(maximumLoadTime: Limit, maximumPageCount: maximumPageCount);
        var document = new PrintableDocument("<!DOCTYPE html>" + markup) { Limits = limits };
        var start = TimeProvider.System.GetTimestamp();
        var pages = await PaginatedDocument.Create(document, options, TestContext.Current.CancellationToken);
        TestContext.Current.SendDiagnosticMessage($"{name}: {pages.PageSizes.Length} pages, {pages.Outcome}, {TimeProvider.System.GetElapsedTime(start).TotalMilliseconds:0} ms");
        Assert.NotEqual(LoadOutcome.TimedOut, pages.Outcome);
    }
}
