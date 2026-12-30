using HyperText.Editing.Carets;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Positions;
using Xunit;

namespace HyperText.Editing.Tests;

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
    // A large first letter beside the other ones
    [InlineData("<style>div::first-letter { float: left; font-size: 20px; line-height: 20px }</style><div>[]abc</div>", 0, 0)]
    [InlineData("<style>div::first-letter { float: left; font-size: 20px; line-height: 20px }</style><div>a[]bc</div>", 20, 0)]
    [InlineData("<style>div::first-letter { float: left; font-size: 20px; line-height: 20px }</style><div>ab[]c</div>", 30, 0)]
    [InlineData("<style>div::first-letter { font-size: 20px; line-height: 20px }</style><div>ab[]c</div>", 30, 8)]
    public void FindsPlace(string markup, int left, int top)
    {
        using var message = new EditedMessage(markup, StyleSheet);
        var place = message.CreateFinder(PageWidth, out _).Find(new CaretPosition(message.Document.Selection.Focus!.Value));
        Assert.NotNull(place);
        Assert.Equal($"{left} {top}", $"{place.PageRect.Left.ToSingle():0} {place.PageRect.Top.ToSingle():0}");
    }

    // The paragraph goes on at the end of a text, even if the text has the other direction. The caret then stays at one side of the
    // line while the user types words, spaces and full stops.
    [Theory]
    [InlineData("<div dir=\"rtl\">[]ab</div>", 99)]
    [InlineData("<div dir=\"rtl\">a[]b</div>", 90)]
    [InlineData("<div dir=\"rtl\">ab[]</div>", 80)]
    [InlineData("<div dir=\"rtl\">ab&nbsp;[]</div>", 70)]
    [InlineData("<div dir=\"rtl\">ab c[]</div>", 60)]
    [InlineData("<div dir=\"rtl\">ab c.[]</div>", 50)]
    [InlineData("<div dir=\"rtl\">ab <b>c[]</b></div>", 60)]
    [InlineData("<div dir=\"rtl\">א ab[]</div>", 60)]
    [InlineData("<div dir=\"rtl\">ab[] א</div>", 80)]
    [InlineData("<div dir=\"rtl\">א[]</div>", 90)]
    [InlineData("<div>[]אב</div>", 0)]
    [InlineData("<div>א[]ב</div>", 10)]
    [InlineData("<div>אב[]</div>", 20)]
    [InlineData("<div>a אב[]</div>", 40)]
    [InlineData("<div>a אב.[]</div>", 50)]
    [InlineData("<div>אב[] a</div>", 20)]
    [InlineData("<div>אב 12[]</div>", 50)]
    public void FindsPlaceBetweenDirections(string markup, int left)
    {
        FindsPlace(markup, left, 0);
    }

    // A click at the right end of a text leads to the place of the caret there.
    [Theory]
    [InlineData("<div dir=\"rtl\">[]ab c</div>")]
    [InlineData("<div dir=\"rtl\">[]אב ab גד</div>")]
    [InlineData("<div>[]אב ab גד 12</div>")]
    [InlineData("<div>[]אב ab</div>")]
    public void ClickAndCaretAgree(string markup)
    {
        const int LetterWidth = 10;
        const int HalfHeight = 5;
        using var message = new EditedMessage(markup, StyleSheet);
        var finder = message.CreateFinder(PageWidth, out var page);
        for (var letter = 0; letter * LetterWidth <= PageWidth; letter++)
        {
            var point = new PhysicalOffset(LayoutUnit.FromPixels(letter * LetterWidth), LayoutUnit.FromPixels(HalfHeight));
            var position = PositionFinder.Find(page, point);
            var place = finder.Find(new CaretPosition(position!.Value));
            var distance = float.Abs(place!.PageRect.Left.ToSingle() - (letter * LetterWidth));
            Assert.True(distance <= 1 || IsOutside(page, letter * LetterWidth), $"The click at letter {letter} leads to {place.PageRect.Left.ToSingle()}.");
        }
    }

    // Whether a place is beside the text of the first line.
    private static bool IsOutside(BoxFragment page, int place)
    {
        var block = page;
        while (block.Lines.IsEmpty)
        {
            block = block.Children[0].Fragment;
        }

        var line = block.Lines[0].Rect;
        return place < line.Left.ToSingle() || place > line.Right.ToSingle();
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
    [InlineData("<div>ab</div><div>c[]d</div>", CaretMovement.DocumentStart, "<div>[]ab</div><div>cd</div>")]
    [InlineData("<div>a[]b</div><div>cd</div>", CaretMovement.DocumentEnd, "<div>ab</div><div>cd[]</div>")]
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
