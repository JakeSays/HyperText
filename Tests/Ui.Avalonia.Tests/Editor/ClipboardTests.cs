using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Media.Imaging;
using HyperText.Editing.Cleaning;
using HyperText.Ui.Avalonia.Transfer;
using HyperText.Ui.Common.Html;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Editor;

// Cutting, copying and pasting
public sealed class ClipboardTests
{
    private const KeyModifiers Command = KeyModifiers.Control;

    [Fact]
    public Task CutTextComesBack()
    {
        return EditorWindow.Run("<p>one <b>two</b></p><p>three</p>", static async window =>
        {
            var markup = window.Markup;
            window.Press(Key.End, KeyModifiers.Shift);
            await window.Editor.Cut();
            Assert.Equal("<p><br></p><p>three</p>", window.Markup);
            Assert.Equal("one two", await FindClipboard(window).TryGetTextAsync());
            await window.Editor.Paste();
            Assert.Equal(markup, window.Markup);
        });
    }

    // The shortcuts do the same as the methods.
    [Fact]
    public Task KeysUseClipboard()
    {
        return EditorWindow.Run("<p>one <b>two</b></p>", static async window =>
        {
            await FindClipboard(window).ClearAsync();
            window.Press(Key.A, Command);
            window.Press(Key.C, Command);
            await WaitForText(window, "one two");
            window.Press(Key.X, Command);
            await EditorWindow.WaitFor(() => window.Editor.IsEmpty);
            window.Press(Key.V, Command);
            await window.WaitForMarkup("<div>one <b>two</b></div>");
            window.Press(Key.A, Command);
            window.Press(Key.V, Command | KeyModifiers.Shift);
            await window.WaitForMarkup("<div>one two</div>");
        });
    }

    // Other programs get the look together with the text, and nothing that only this message has.
    [Fact]
    public Task CopyHasSeveralForms()
    {
        return EditorWindow.Run("<p id=\"x\">one <i>two</i></p>", static async window =>
        {
            window.Press(Key.A, Command);
            await window.Editor.Copy();
            var content = await FindClipboard(window).TryGetValueAsync(ClipboardMarkup.Format);
            var markup = ClipboardMarkup.Decode(content!);
            Assert.Contains("<i>two</i>", markup, StringComparison.Ordinal);
            Assert.DoesNotContain("id=", markup, StringComparison.Ordinal);
            Assert.Null(await FindClipboard(window).TryGetBitmapAsync());
        });
    }

    [Fact]
    public Task NothingChangesWithoutSelection()
    {
        return EditorWindow.Run("<p>one</p>", static async window =>
        {
            await FindClipboard(window).SetTextAsync("x");
            await window.Editor.Cut();
            await window.Editor.Copy();
            Assert.Equal("<p>one</p>", window.Markup);
            Assert.Equal("x", await FindClipboard(window).TryGetTextAsync());

            await FindClipboard(window).ClearAsync();
            window.Press(Key.A, Command);
            await window.Editor.Paste();
            Assert.Equal("<p>one</p>", window.Markup);
        });
    }

    [Theory]
    [InlineData(PasteMode.KeepFormatting, "<p>a<b style=\"color: red\">x</b></p>")]
    [InlineData(PasteMode.MatchDestination, "<p>a<b>x</b></p>")]
    [InlineData(PasteMode.PlainText, "<p>ax text</p>")]
    public Task SettingDecidesAboutLook(PasteMode mode, string expected)
    {
        return EditorWindow.Run("<p>a</p>", async window =>
        {
            window.Editor.PasteMode = mode;
            window.Press(Key.End);
            await FindClipboard(window).SetDataAsync(TransferData.Create("x text", "<b style=\"color: red\" onclick=\"y\">x</b><script>z</script>"));
            await window.Editor.Paste();
            Assert.Equal(expected, window.Markup);
        });
    }

    // Content that is too large or empty leads to the text.
    [Theory]
    [InlineData(10, "<b>x</b><i>y</i>")]
    [InlineData(1000, "<script>x</script>")]
    [InlineData(1000, "")]
    public Task TextReplacesUnusableMarkup(int maximumSize, string markup)
    {
        return EditorWindow.Run("<p>a</p>", async window =>
        {
            window.Editor.Limits = new HtmlLimits(maximumPasteSize: maximumSize);
            window.Press(Key.End);
            await FindClipboard(window).SetDataAsync(TransferData.Create("text", markup));
            await window.Editor.Paste();
            Assert.Equal("<p>atext</p>", window.Markup);
        });
    }

    // Lines of a text become lines of the message.
    [Fact]
    public Task TextKeepsItsLines()
    {
        return EditorWindow.Run("<div>ab</div>", static async window =>
        {
            window.Press(Key.Right);
            await FindClipboard(window).SetTextAsync("one\r\n<b>two</b>");
            await window.Editor.Paste();
            Assert.Equal("<div>aone</div><div>&lt;b&gt;two&lt;/b&gt;b</div>", window.Markup);
        });
    }

    [Fact]
    public Task PlainTextMessageOnlyGetsText()
    {
        return EditorWindow.Run("<div>a</div>", static async window =>
        {
            window.Editor.AllowFormatting = false;
            window.Press(Key.End);
            await FindClipboard(window).SetDataAsync(TransferData.Create("x", "<b>x</b>"));
            await window.Editor.Paste();
            Assert.DoesNotContain("<b>", window.Markup, StringComparison.Ordinal);
            Assert.Equal("ax\n", window.Editor.GetPlainText());
        });
    }

    // A picture becomes a part of the message. Copying only this picture offers its pixels to other
    // programs.
    [Fact]
    public Task PictureBecomesPartOfMessage()
    {
        return EditorWindow.Run("<p>a</p>", static async window =>
        {
            using var picture = new WriteableBitmap(new PixelSize(20, 10), new Vector(96, 96));
            await FindClipboard(window).SetBitmapAsync(picture);
            await window.Editor.Paste();
            Assert.Contains("<img ", window.Markup, StringComparison.Ordinal);
            var image = Assert.Single(window.Editor.CreateMessage()!.EmbeddedImages);
            Assert.Equal("image/png", image.MediaType);

            window.Press(Key.Home);
            window.Press(Key.Right, KeyModifiers.Shift);
            await window.Editor.Copy();
            using var copy = await FindClipboard(window).TryGetBitmapAsync();
            Assert.Equal(new PixelSize(20, 10), copy!.PixelSize);
        });
    }

    // Pictures become a part of the text, and the host gets the other files.
    [Fact]
    public Task HostGetsFiles()
    {
        return EditorWindow.Run("<p>a</p>", static async window =>
        {
            var folder = Directory.CreateTempSubdirectory();
            try
            {
                string[] names = [];
                window.Editor.FilesReceived += (_, e) => names = [.. e.Items.Select(static item => item.Name)];
                var data = await TransferData.CreateFiles(window.Editor, folder.FullName, "text", TransferData.Picture, "other");
                await FindClipboard(window).SetDataAsync(data);
                await window.Editor.Paste();
                Assert.Equal(["0.txt", "2.txt"], names);
                Assert.Contains("<img ", window.Markup, StringComparison.Ordinal);
                Assert.Equal(TransferData.Picture, Encoding.UTF8.GetString(window.Editor.CreateMessage()!.EmbeddedImages.Single().Data.Span));
            }
            finally
            {
                folder.Delete(true);
            }
        });
    }

    private static IClipboard FindClipboard(EditorWindow window)
    {
        return TopLevel.GetTopLevel(window.Editor)!.Clipboard!;
    }

    private static async Task WaitForText(EditorWindow window, string expected)
    {
        const int MaximumWaitCount = 500;
        const int WaitTime = 10;
        for (var i = 0; i < MaximumWaitCount && await FindClipboard(window).TryGetTextAsync() != expected; i++)
        {
            await Task.Delay(WaitTime, TestContext.Current.CancellationToken);
        }

        Assert.Equal(expected, await FindClipboard(window).TryGetTextAsync());
    }
}
