using System.Threading.Tasks;
using Avalonia.Media;
using HyperText.Painting;
using HyperText.Ui.Common.Html;
using Xunit;
using DrawingColor = System.Drawing.Color;

namespace HyperText.Ui.Avalonia.Tests.Editor;

public sealed class DarkColorTests
{
    // The colors are only on the screen. The message that the user sends has its usual ones.
    [Fact]
    public Task ColorsAreNotPartOfMessage()
    {
        return EditorWindow.Run("<div>a <span style=\"color: #ff0000\">b</span></div>", static window =>
        {
            var html = window.Editor.CreateMessage()!.Html;
            window.Editor.DarkBackground = Color.FromRgb(0x10, 0x20, 0x30);
            window.Editor.UnsupportedDarkMode = UnsupportedDarkMode.Recolor;
            window.Editor.ColorScheme = ColorScheme.Dark;
            window.Update();
            Assert.Equal(html, window.Editor.CreateMessage()!.Html);
            Assert.Equal(DrawingColor.FromArgb(0, 0, 0), window.Editor.State!.Text.Color);

            window.Type("x");
            Assert.Equal("<div>xa <span style=\"color: #ff0000\">b</span></div>", window.Markup);
        });
    }

    [Theory]
    [InlineData(UnsupportedDarkMode.ShowAsDesigned, 0xFF, 0xFF, 0xFF)]
    [InlineData(UnsupportedDarkMode.Recolor, 0x10, 0x20, 0x30)]
    public Task HostChoosesBackground(UnsupportedDarkMode mode, byte red, byte green, byte blue)
    {
        return EditorWindow.Run("<div>a</div>", window =>
        {
            window.Editor.DarkBackground = Color.FromRgb(0x10, 0x20, 0x30);
            window.Editor.UnsupportedDarkMode = mode;
            window.Editor.ColorScheme = ColorScheme.Dark;
            window.Update();
            Assert.Equal(Color.FromRgb(red, green, blue), window.FindPixel(200, 100));
        });
    }
}
