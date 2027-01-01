using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Input;
using HyperText.Editing.Commands;
using HyperText.Editing.Email;
using HyperText.Layout.Loading;
using HyperText.Painting.Loading;
using HyperText.Parsing;
using HyperText.Style.Selectors;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Editor;

// Replies, forwarded messages and drafts
public sealed class OriginalTests
{
    private const string Original = "<style>p { color: red }</style><p>original <span style=\"display: none\">hidden</span></p>"
        + "<script>x</script><a href=\"b.html\">link</a><img src=\"https://a.example/track.gif\" width=1 height=1>";

    // The new text comes first, and the quote looks like the original.
    [Fact]
    public Task ReplyContainsQuote()
    {
        return EditorWindow.Run("", static async window =>
        {
            Assert.Equal(LoadOutcome.Complete, await window.Editor.StartReply(Original, "Somebody\nwrote:", "https://a.example/"));
            var body = window.Editor.Document!.Body!;
            Assert.Equal("<div><br></div>", body.FirstElementChild!.OuterHtml);
            var quote = Assert.Single(body.QuerySelectorAll("blockquote"));
            Assert.Contains("color: red", quote.InnerHtml, StringComparison.Ordinal);
            Assert.Contains("href=\"https://a.example/b.html\"", quote.InnerHtml, StringComparison.Ordinal);
            Assert.DoesNotContain("hidden", quote.InnerHtml, StringComparison.Ordinal);
            Assert.DoesNotContain("script", quote.InnerHtml, StringComparison.Ordinal);
            Assert.DoesNotContain("track", quote.InnerHtml, StringComparison.Ordinal);
            Assert.Contains("Somebody", window.Markup, StringComparison.Ordinal);
            Assert.False(window.Editor.State!.IsModified);
            Assert.False(window.Editor.State.CanUndo);

            window.Type("new");
            Assert.Equal("<div>new</div>", body.FirstElementChild!.OuterHtml);
            Assert.True(window.Editor.State!.IsModified);
        });
    }

    // Everything of a forwarded message belongs to the message itself.
    [Fact]
    public Task ForwardedMessageIsNotAQuote()
    {
        return EditorWindow.Run("", static async window =>
        {
            await window.Editor.StartForward(Original, "From: somebody");
            Assert.Empty(window.Editor.Document!.QuerySelectorAll("blockquote"));
            Assert.Contains("original", window.Markup, StringComparison.Ordinal);
            var text = window.Editor.GetPlainText();
            Assert.Contains("From: somebody", text, StringComparison.Ordinal);
            Assert.DoesNotContain("> original", text, StringComparison.Ordinal);
        });
    }

    [Theory]
    [InlineData(QuotedCss.Override, false)]
    [InlineData(QuotedCss.KeepOriginal, true)]
    public Task HostDecidesAboutStyleSheets(QuotedCss css, bool isOriginal)
    {
        return EditorWindow.Run("", async window =>
        {
            window.Editor.QuotedCss = css;
            await window.Editor.StartReply(Original, "");
            var message = window.Editor.CreateMessage()!;
            Assert.Equal(isOriginal, message.Html.Contains("<style", StringComparison.Ordinal));
            Assert.Equal(isOriginal, message.Html.Contains("hidden", StringComparison.Ordinal));
            Assert.Equal(isOriginal, message.HasHiddenContent);
            Assert.DoesNotContain("hidden", message.PlainText, StringComparison.Ordinal);
        });
    }

    // The style sheets of the original can be files, which only the host can deliver.
    [Fact]
    public Task HostDeliversFilesOfOriginal()
    {
        return EditorWindow.Run("", static async window =>
        {
            var uris = new List<string>();
            window.Editor.ResourceProvider = new FileProvider(uris);
            await window.Editor.StartReply("<link rel=stylesheet href=\"a.css\"><p>text</p><img src=\"cid:b\">", "", "https://a.example/");
            Assert.Contains("a.css https://a.example/a.css", uris);
            Assert.Contains("color: blue", window.Markup, StringComparison.Ordinal);
            Assert.Contains("src=\"cid:b\"", window.Markup, StringComparison.Ordinal);
            Assert.Equal(["b"], window.Editor.CreateMessage()!.ReferencedContentIds);
        });
    }

    // A draft continues where the message has ended, together with its pictures.
    [Fact]
    public Task DraftContinuesMessage()
    {
        return EditorWindow.Run("", static async window =>
        {
            await window.Editor.StartReply("<p>original</p>", "Somebody wrote:");
            window.Type("a ");
            window.Press(Key.B, KeyModifiers.Control);
            window.Type("b");
            await window.Editor.InsertImage(Encoding.UTF8.GetBytes(TransferData.Picture), "c.svg");
            var markup = window.Markup;
            var message = window.Editor.CreateMessage()!;
            var image = Assert.Single(message.EmbeddedImages);
            Assert.Contains($"src=\"cid:{image.ContentId}\"", message.Html, StringComparison.Ordinal);
            Assert.StartsWith("a b", message.PlainText, StringComparison.Ordinal);

            await window.Editor.StartDocument();
            Assert.DoesNotContain("original", window.Markup, StringComparison.Ordinal);
            await window.Editor.Load(message.Html);
            Assert.Equal(markup, window.Markup);
            Assert.Equal(message.PlainText, window.Editor.CreateMessage()!.PlainText);
        });
    }

    // The state shows whether the user has changed something since the message was saved.
    [Fact]
    public Task SavedMessageCountsAsUnchanged()
    {
        return EditorWindow.Run("<p>a</p>", static window =>
        {
            Assert.False(window.Editor.State!.IsModified);
            window.Type("b");
            Assert.True(window.Editor.State!.IsModified);
            window.Editor.MarkSaved();
            Assert.False(window.Editor.State!.IsModified);
            window.Editor.Execute(EditCommands.Undo);
            Assert.True(window.Editor.State!.IsModified);
            window.Editor.Execute(EditCommands.Redo);
            Assert.False(window.Editor.State!.IsModified);
        });
    }

    // Only the last message counts if the host starts several ones.
    [Fact]
    public Task LastMessageCounts()
    {
        // A short message could be complete before the second one starts.
        const int ParagraphCount = 100_000;
        var original = string.Concat(Enumerable.Repeat("<p>first</p>", ParagraphCount));
        return EditorWindow.Run("", async window =>
        {
            var first = window.Editor.StartReply(original, "");
            var second = window.Editor.Load("<p>second</p>");
            Assert.Equal(LoadOutcome.Canceled, await first);
            Assert.Equal(LoadOutcome.Complete, await second);
            Assert.Equal("<p>second</p>", window.Markup);
        });
    }

    // Only delivers style sheets.
    private sealed class FileProvider : ResourceProvider
    {
        private readonly List<string> _uris;

        public FileProvider(List<string> uris)
        {
            _uris = uris;
        }

        public override Task<ResourceContent?> Load(ResourceRequest request, CancellationToken cancellationToken)
        {
            _uris.Add($"{request.Uri} {request.ResolvedUri}");
            var content = request.Kind is ResourceKind.StyleSheet
                ? new ResourceContent(Encoding.UTF8.GetBytes("p { color: blue }"))
                : null;
            return Task.FromResult(content);
        }
    }
}
