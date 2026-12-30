using HyperText.Editing.Carets;
using HyperText.Editing.Cleaning;
using HyperText.Editing.Commands;
using HyperText.Editing.Output;
using HyperText.Editing.Tests.Cleaning;
using HyperText.Layout.Geometry;
using HyperText.Parsing;
using Xunit;

namespace HyperText.Editing.Tests;

// Formulas in copied, pasted and edited messages. The caret can only be beside them.
public sealed class FormulaTests
{
    private const string Formula = "<math><mfrac linethickness=\"2px\"><mi>a</mi><msup><mi>b</mi><mn>2</mn></msup></mfrac></math>";

    [Theory]
    [InlineData(Formula)]
    [InlineData("<math display=\"block\"><mo stretchy=\"false\">(</mo><mi mathvariant=\"normal\">x</mi></math>")]
    public void CopiesStayTheSame(string markup)
    {
        Assert.Equal("<p>a " + markup + "</p>", CleanedMessage.Clean("<!DOCTYPE html><p>a " + markup));
    }

    [Theory]
    [InlineData(Formula, Formula)]
    [InlineData("<math class=\"a\" id=\"b\"><mi onclick=\"c()\" mathcolor=\"red\">x</mi></math>", "<math><mi mathcolor=\"red\">x</mi></math>")]
    [InlineData("<math><mtext><b class=\"a\">x</b></mtext></math>", "<math><mtext><b>x</b></mtext></math>")]
    // Outside of a formula, the names of the elements do not have a meaning.
    [InlineData("<p><mi>x</mi></p>", "<p>x</p>")]
    public void PastedFormulasStay(string markup, string expected)
    {
        var content = CleanedMessage.Create("<!DOCTYPE html>" + markup);
        PasteFilter.Apply(content, PasteMode.KeepFormatting);
        Assert.Equal(expected, content.InnerHtml);
    }

    [Theory]
    [InlineData("<div>a[]" + Formula + "b</div>", "<div>a" + Formula + "[]b</div>")]
    [InlineData("<div>" + Formula + "[]</div><div>b</div>", "<div>" + Formula + "</div><div>[]b</div>")]
    public void CaretMovesPastFormula(string markup, string expected)
    {
        const int PageWidth = 300;
        using var message = new EditedMessage(markup);
        var finder = message.CreateFinder(PageWidth, out var page);
        LayoutUnit? place = null;
        var caret = new CaretMover(message.Editor.Session.Tree, page, finder)
            .Move(new CaretPosition(message.Document.Selection.Focus!.Value), CaretMovement.NextLetter, LayoutUnit.FromPixels(PageWidth), ref place);
        message.Document.Selection.Collapse(caret.Position.Node, caret.Position.Offset);
        Assert.Equal(expected, message.GetMarkup());
    }

    [Fact]
    public void DeletionRemovesWholeFormula()
    {
        EditedMessage.Check("<div>a" + Formula + "[]b</div>", "<div>a[]b</div>", EditCommands.DeleteBackward);
        EditedMessage.Check("<div>a[]" + Formula + "b</div>", "<div>a[]b</div>", EditCommands.DeleteForward);
    }

    [Theory]
    [InlineData("<div>a " + Formula + "</div>", "a a/(b^2)\n")]
    [InlineData("<div>a</div><math display=\"block\" alttext=\"x^2\"><mi>y</mi></math><div>b</div>", "a\nx^2\nb\n")]
    public void PlainTextHasFormulasInOneLine(string markup, string expected)
    {
        using var message = new EditedMessage("[]" + markup);
        Assert.Equal(expected, new PlainTextWriter(message.Editor.Session).Write());
    }
}
