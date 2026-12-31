using System;
using System.Linq;
using System.Threading;
using Xunit;

namespace HyperText.Layout.Tests;

// Elements can be nested so deeply that the stack of the thread is too small. The innermost boxes
// are empty then. Which box this is depends on the size of the stack, so each test tries out many
// sizes.
public sealed class DeepNestingTests
{
    private const int Depth = 200;
    private const int SizeCount = 24;
    private const int FirstSize = 300_000;

    // Smaller than the part of the stack that a single box needs
    private const int SizeStep = 1_700;

    [Theory]
    [InlineData("<div>a")]
    [InlineData("<span>a<div style=\"position: relative\">")]
    [InlineData("<table><tr><td>a")]
    [InlineData("<table style=\"border-collapse: collapse\"><caption>a</caption><tr><td>a<td style=\"vertical-align: baseline\">")]
    [InlineData("<div style=\"display: flex; align-items: baseline\"><p>a</p><div>")]
    [InlineData("<div style=\"display: grid; align-items: last baseline\"><p>a</p><div>")]
    [InlineData("<div style=\"display: inline-block\">a")]
    [InlineData("<div style=\"float: left\">a")]
    [InlineData("<div style=\"position: absolute; right: 1px\">a")]
    [InlineData("<div style=\"columns: 2\">a")]
    [InlineData("<fieldset><legend>a</legend>")]
    [InlineData("<math><msqrt><mi>a</mi><mfrac><mi>a</mi><mrow>")]
    [InlineData("<ruby>a<rt>")]
    public void InnermostBoxesAreEmpty(string tags)
    {
        var markup = string.Concat(Enumerable.Repeat(tags, Depth));
        for (var i = 0; i < SizeCount; i++)
        {
            Exception? problem = null;
            var thread = new Thread(() => problem = Record.Exception(() => LayOut(markup)), FirstSize + (i * SizeStep));
            thread.Start();
            thread.Join();
            Assert.Null(problem);
        }
    }

    private static void LayOut(string markup)
    {
        using var page = new UpdatedPage(markup);
    }
}
