using Std.Html.Editing.Carets;
using Std.Html.Layout.Geometry;
using Xunit;

namespace Std.Html.Editing.Tests;

// Every letter is a square with 10 pixels, and so is the height of the lines.
public sealed class CaretTests
{
    private const string StyleSheet = "body { margin: 0; font: 10px/10px Ahem } p, ul { margin: 10px 0 } td { padding: 0 } table { border-spacing: 0 }";
    private const int PageWidth = 100;

    [Theory]
    [InlineData("<div>ab[]c</div>", 20, 0)]
    [InlineData("<div>[]abc</div>", 0, 0)]
    [InlineData("<div>abc[]</div>", 30, 0)]
    [InlineData("<div>a<b>b[]</b>c</div>", 20, 0)]
    [InlineData("<div>a</div><div>[]<br></div>", 0, 10)]
    [InlineData("<div>a<br>[]b</div>", 0, 10)]
    [InlineData("<div>a<br>[]<br></div>", 0, 10)]
    [InlineData("<p>a</p><p>b[]</p>", 10, 30)]
    [InlineData("<div>  a  \n  b[]</div>", 30, 0)]
    [InlineData("<div style=\"text-align: right\">ab[]</div>", 99, 0)]
    [InlineData("<div style=\"text-align: center\">[]<br></div>", 50, 0)]
    [InlineData("<div>abcd efgh []ijkl</div>", 0, 10)]
    [InlineData("<table><tr><td style=\"height: 10px; width: 30px\"></td><td style=\"width: 30px\">[]</td></tr></table>", 30, 0)]
    [InlineData("<div>a<img style=\"width: 20px; height: 40px\">[]</div>", 29, 32)]
    [InlineData("<div>a<img style=\"width: 20px; height: 40px\">[]b</div>", 30, 32)]
    [InlineData("<div dir=\"rtl\">אב[]</div>", 80, 0)]
    [InlineData("<div>אב[]</div>", 0, 0)]
    public void FindsPlace(string markup, int left, int top)
    {
        using var message = new EditedMessage(markup, StyleSheet);
        var place = message.CreateFinder(PageWidth, out _).Find(new CaretPosition(message.Document.Selection.Focus!.Value));
        Assert.NotNull(place);
        Assert.Equal($"{left} {top}", $"{place.PageRect.Left.ToSingle():0} {place.PageRect.Top.ToSingle():0}");
    }

    [Theory]
    [InlineData("<div>a[]b</div>", CaretMovement.NextLetter, "<div>ab[]</div>")]
    [InlineData("<div>a[]b</div>", CaretMovement.PreviousLetter, "<div>[]ab</div>")]
    [InlineData("<div>a[]👨‍👩‍👧b</div>", CaretMovement.NextLetter, "<div>a👨‍👩‍👧[]b</div>")]
    [InlineData("<div>a[]</div>\n<div>\n b</div>", CaretMovement.NextLetter, "<div>a</div>\n<div>\n []b</div>")]
    [InlineData("<div>a</div>\n<div>[]b</div>", CaretMovement.PreviousLetter, "<div>a[]</div>\n<div>b</div>")]
    [InlineData("<div>a[]  \n b</div>", CaretMovement.NextLetter, "<div>a [] \n b</div>")]
    [InlineData("<div>a[]<br><br>b</div>", CaretMovement.NextLetter, "<div>a<br>[]<br>b</div>")]
    [InlineData("<div>a[]<img>b</div>", CaretMovement.NextLetter, "<div>a<img>[]b</div>")]
    [InlineData("<div>a[]</div><hr><div>b</div>", CaretMovement.NextLetter, "<div>a</div>[]<hr><div>b</div>")]
    [InlineData("<div>a[]</div><ul><li></li></ul>", CaretMovement.NextLetter, "<div>a</div><ul><li>[]</li></ul>")]
    [InlineData("<div>ab c[]d ef</div>", CaretMovement.PreviousWord, "<div>ab []cd ef</div>")]
    [InlineData("<div>ab</div><div>c[]d</div>", CaretMovement.MessageStart, "<div>[]ab</div><div>cd</div>")]
    [InlineData("<div>a[]b</div><div>cd</div>", CaretMovement.MessageEnd, "<div>ab</div><div>cd[]</div>")]
    [InlineData("<div>ab</div><div>c[]d</div>", CaretMovement.PreviousParagraph, "<div>ab</div><div>[]cd</div>")]
    [InlineData("<div>abcd efgh ij[]kl</div>", CaretMovement.LineStart, "<div>abcd efgh []ijkl</div>")]
    [InlineData("<div>ab[]cd efgh ijkl</div>", CaretMovement.LineEnd, "<div>abcd efgh[] ijkl</div>")]
    [InlineData("<div>ab[]cd</div><div>ef</div>", CaretMovement.LineDown, "<div>abcd</div><div>ef[]</div>")]
    [InlineData("<div>abcd</div><p>ef[]</p>", CaretMovement.LineUp, "<div>ab[]cd</div><p>ef</p>")]
    [InlineData("<div>abcd efgh ijk[]l</div>", CaretMovement.LineUp, "<div>abc[]d efgh ijkl</div>")]
    [InlineData("<div>ab[]cd</div>", CaretMovement.LineDown, "<div>abcd[]</div>")]
    [InlineData("<div>ab[]cd</div>", CaretMovement.LineUp, "<div>[]abcd</div>")]
    [InlineData("<div>[]a</div><ul><li>b</li></ul>", CaretMovement.LineDown, "<div>a</div><ul><li>[]b</li></ul>")]
    [InlineData("<div>a[]b</div><div><br></div><div>cd</div>", CaretMovement.LineDown, "<div>ab</div><div>[]<br></div><div>cd</div>")]
    internal void Moves(string markup, CaretMovement movement, string expected)
    {
        using var message = new EditedMessage(markup, StyleSheet);
        Move(message, movement, 1);
        Assert.Equal(expected, message.GetMarkup());
    }

    [Fact]
    public void MovesBelowCellOfTable()
    {
        const string Markup = "<table><tbody><tr><td>a[]</td><td>b<br>c<br>d</td></tr><tr><td>e</td><td>f</td></tr></tbody></table>";
        using var message = new EditedMessage(Markup, StyleSheet);
        Move(message, CaretMovement.LineDown, 1);
        Assert.Equal("<table><tbody><tr><td>a</td><td>b<br>c<br>d</td></tr><tr><td>e[]</td><td>f</td></tr></tbody></table>", message.GetMarkup());
    }

    [Fact]
    public void KeepsHorizontalPlaceAfterShortLine()
    {
        using var message = new EditedMessage("<div>abcd[]e</div><div>a</div><div>abcde</div>", StyleSheet);
        Move(message, CaretMovement.LineDown, 2);
        Assert.Equal("<div>abcde</div><div>a</div><div>abcd[]e</div>", message.GetMarkup());
    }

    private static void Move(EditedMessage message, CaretMovement movement, int count)
    {
        var finder = message.CreateFinder(PageWidth, out var page);
        var mover = new CaretMover(message.Editor.Session.Tree, page, finder);
        var caret = new CaretPosition(message.Document.Selection.Focus!.Value);
        LayoutUnit? place = null;
        for (var i = 0; i < count; i++)
        {
            caret = mover.Move(caret, movement, LayoutUnit.FromPixels(PageWidth), ref place);
        }

        message.Document.Selection.Collapse(caret.Position.Node, caret.Position.Offset);
    }
}
