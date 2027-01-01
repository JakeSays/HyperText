using System;
using System.Text;
using System.Threading.Tasks;
using HyperText.Editing.Cleaning;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Editor;

public sealed class InsertionTests
{
    private const string EmptyLine = "<div><br></div>";

    // A picture with 100 x 50 pixels
    private const string Picture =
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"100\" height=\"50\"><rect width=\"100\" height=\"50\"/></svg>";

    [Fact]
    public Task HostExchangesSignature()
    {
        return EditorWindow.Run(EmptyLine, static async window =>
        {
            Assert.True(await window.Editor.SetSignature("one", true));
            Assert.True(await window.Editor.SetSignature("two", true));
            Assert.Contains(">two</div>", window.Markup);
            Assert.DoesNotContain("one", window.Markup);

            // The host can remove it and add another one later.
            Assert.True(await window.Editor.SetSignature("", true));
            Assert.DoesNotContain("two", window.Markup);
            Assert.True(await window.Editor.SetSignature("three", true));
            Assert.Contains(">three</div>", window.Markup);
        });
    }

    [Fact]
    public Task ChangedSignatureStays()
    {
        return EditorWindow.Run(EmptyLine, static async window =>
        {
            await window.Editor.SetSignature("one", true);
            window.Editor.SelectAll();
            window.Type("x");
            var markup = window.Markup;
            Assert.DoesNotContain("one", markup);
            Assert.False(await window.Editor.SetSignature("two", true));
            Assert.Equal(markup, window.Markup);
            Assert.True(await window.Editor.SetSignature("two"));
            Assert.Contains(">two</div>", window.Markup);
        });
    }

    [Theory]
    [InlineData(PasteMode.KeepFormatting, "<div><b style=\"color: red\">a</b></div><div>b</div>")]
    [InlineData(PasteMode.MatchDestination, "<div><b>a</b></div><div>b</div>")]
    [InlineData(PasteMode.PlainText, "<div>a</div><div>b</div>")]
    public Task HostDecidesAboutLook(PasteMode mode, string expected)
    {
        return EditorWindow.Run(EmptyLine, async window =>
        {
            Assert.True(await window.Editor.InsertHtml("<div><b style=\"color: red\">a</b></div><div>b</div>", mode));
            Assert.Equal(expected, window.Markup);
        });
    }

    [Theory]
    [InlineData(null, "width: 100px; height: 50px")]
    [InlineData(200.0, "width: 100px; height: 50px")]
    [InlineData(40.0, "width: 40px; height: 20px")]
    public Task HostLimitsWidthOfPicture(double? maximumWidth, string expected)
    {
        return EditorWindow.Run(EmptyLine, async window =>
        {
            var file = Encoding.UTF8.GetBytes(Picture);
            Assert.True(await window.Editor.InsertImage(file, maximumWidth: maximumWidth));
            Assert.Contains(expected, window.Markup, StringComparison.Ordinal);
        });
    }

    [Fact]
    public Task PlainTextCanLackQuotes()
    {
        return EditorWindow.Run("<div>a</div>", static async window =>
        {
            await window.Editor.StartReply("<p>original</p>", "Somebody wrote:");
            window.Type("b");
            Assert.Contains("> original", window.Editor.GetPlainText());
            Assert.Contains("Somebody wrote:", window.Editor.GetPlainText());
            Assert.Equal("b\n", window.Editor.GetPlainText(false));
        });
    }
}
