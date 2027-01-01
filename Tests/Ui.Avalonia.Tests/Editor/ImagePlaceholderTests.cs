using System;
using System.Threading.Tasks;
using Avalonia.Input;
using Avalonia.Media;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Editor;

// Images in a quote that the user has not downloaded
public sealed class ImagePlaceholderTests
{
    private const string Image = "<img src=\"https://a.example/b.png\" width=\"40\" height=\"40\" alt=\"some words\" style=\"display: block\">";

    // The user can select and delete the image as a whole. Its text is not a part of the message.
    [Fact]
    public Task ClickSelectsImage()
    {
        return EditorWindow.Run($"{Image}<p>text</p>", static window =>
        {
            Assert.NotEqual(Colors.White, window.FindPixel(25, 25));
            Assert.Equal($"{Image}<p>text</p>", window.Markup);
            window.Click(25, 25);
            Assert.True(window.Editor.HasSelection);
            Assert.DoesNotContain("words", window.Editor.SelectedText, StringComparison.Ordinal);
            window.Press(Key.Delete);
            Assert.DoesNotContain("<img", window.Markup, StringComparison.Ordinal);
            Assert.Contains("text", window.Markup, StringComparison.Ordinal);
        });
    }
}
