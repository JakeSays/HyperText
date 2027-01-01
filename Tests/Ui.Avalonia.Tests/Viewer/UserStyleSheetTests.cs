using System;
using System.Threading.Tasks;
using Avalonia.Media;
using HyperText.Ui.Avalonia.Tests.Editor;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Viewer;

public sealed class UserStyleSheetTests
{
    private const string Markup = "<style>p { margin: 0; height: 40px; background: blue }</style><p>text</p>";

    [Fact]
    public Task SheetChangesMessage()
    {
        return ViewerWindow.Run(Markup, window =>
        {
            const double X = 200;
            const double Y = 30;
            Assert.Equal(40, window.Viewer.DesiredSize.Height);
            window.Viewer.UserStyleSheet = "p { height: 90px !important; background: lime }";
            Assert.Equal(Colors.Blue, window.FindPixel(X, Y));
            Assert.Equal(90, window.Viewer.DesiredSize.Height);
            window.Viewer.UserStyleSheet = "p { background: lime !important }";
            Assert.Equal(Colors.Lime, window.FindPixel(X, Y));
            Assert.Equal(40, window.Viewer.DesiredSize.Height);
            window.Viewer.UserStyleSheet = null;
            Assert.Equal(Colors.Blue, window.FindPixel(X, Y));
        });
    }

    [Fact]
    public Task SheetAppliesToNextMessage()
    {
        return ViewerWindow.Run("", async window =>
        {
            window.Viewer.UserStyleSheet = "p { height: 90px !important }";
            await window.Viewer.Load(Markup);
            Assert.Equal(Colors.Blue, window.FindPixel(200, 80));
        });
    }

    // The quote contains the computed styles of the original, and the reader of the reply does not
    // have this style sheet.
    [Fact]
    public Task QuoteLacksRulesOfSheet()
    {
        return EditorWindow.Run("", async window =>
        {
            window.Editor.UserStyleSheet = "p { color: #123456 !important; font-family: Arial !important }";
            await window.Editor.StartReply("<p style='color: #00ff00'>original</p>", "Somebody wrote:");
            window.Update();
            var html = window.Editor.CreateMessage()!.Html;
            Assert.Contains("original", html, StringComparison.Ordinal);
            Assert.DoesNotContain("#123456", html, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("rgb(18, 52, 86)", html, StringComparison.Ordinal);
            Assert.DoesNotContain("Arial", html, StringComparison.Ordinal);
        });
    }
}
