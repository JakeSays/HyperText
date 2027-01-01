using System;
using System.Text;
using System.Threading.Tasks;
using HyperText.Editing.Commands;
using HyperText.Editing.Email;
using HyperText.Parsing;
using HyperText.Style.Selectors;
using HyperText.Ui.Avalonia.Editor;
using HyperText.Ui.Avalonia.Email;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Editor;

// The differences between the general editor and the one for email
public sealed class GeneralEditorTests
{
    // A saved document does not need any other files, and can be loaded again.
    [Fact]
    public Task HtmlContainsPictures()
    {
        return TestApplication.Run(static async () =>
        {
            var editor = new HtmlEditor();
            Assert.Equal("", editor.GetHtml());
            await editor.StartDocument();
            Assert.True(await editor.InsertImage(Encoding.UTF8.GetBytes(TransferData.Picture), "a.svg"));
            Assert.Contains("src=\"cid:", editor.Document!.Body!.InnerHtml, StringComparison.Ordinal);
            var html = editor.GetHtml();
            Assert.StartsWith("<!DOCTYPE html><html><head><meta charset=\"utf-8\"></head><body>", html, StringComparison.Ordinal);
            Assert.Contains("src=\"data:image/svg+xml;base64,", html, StringComparison.Ordinal);
            Assert.DoesNotContain("cid:", html, StringComparison.Ordinal);

            await editor.Load(html);
            Assert.Contains("src=\"cid:", editor.Document!.Body!.InnerHtml, StringComparison.Ordinal);
            Assert.Equal(html, editor.GetHtml());
        });
    }

    // In a reply, the user comments on the quote. In all other documents, the user writes the
    // quote.
    [Fact]
    public Task EnterDependsOnEditor()
    {
        return TestApplication.Run(static async () =>
        {
            Assert.Equal(1, await CountQuotesAfterEnter(new HtmlEditor()));
            Assert.Equal(2, await CountQuotesAfterEnter(new EmailEditor()));
            Assert.Equal(1, await CountQuotesAfterEnter(new EmailEditor { EnterInQuote = EnterInQuote.StayInQuote }));
        });
    }

    [Fact]
    public Task HostChoosesKindOfQuotes()
    {
        return TestApplication.Run(static async () =>
        {
            Assert.Equal("<blockquote><p>a</p></blockquote>", await Quote(new HtmlEditor()));
            Assert.StartsWith("<blockquote type=\"cite\" ", await Quote(new HtmlEditor { UseCiteQuotes = true }), StringComparison.Ordinal);
            Assert.StartsWith("<blockquote type=\"cite\" ", await Quote(new EmailEditor()), StringComparison.Ordinal);
            Assert.Equal("<blockquote><p>a</p></blockquote>", await Quote(new EmailEditor { UseCiteQuotes = false }));
        });
    }

    private static async Task<int> CountQuotesAfterEnter(HtmlEditor editor)
    {
        await editor.Load("<blockquote>ab</blockquote>");
        var document = editor.Document!;
        var text = document.QuerySelector("blockquote")!.FirstChild!;
        document.Selection.SetBaseAndExtent(text, 1, text, 1);
        Assert.True(editor.Execute(EditCommands.InsertParagraph));
        return document.QuerySelectorAll("blockquote").Length;
    }

    private static async Task<string> Quote(HtmlEditor editor)
    {
        await editor.Load("<p>a</p>");
        Assert.True(editor.Execute(EditCommands.ToggleQuote));
        return editor.Document!.Body!.InnerHtml;
    }
}
