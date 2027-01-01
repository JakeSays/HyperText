using System.Threading.Tasks;
using Avalonia.Input;
using HyperText.Editing.Commands;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Editor;

// Text that does not define a font gets the one of the host.
public sealed class DefaultFontTests
{
    // The width of these letters is different in every font. Both fonts are available on all
    // systems, or have a replacement with the same widths.
    private const string Text = "The quick brown fox";
    private const string Sans = "Arial";
    private const string Serif = "Times New Roman";

    [Fact]
    public Task HostChoosesFont()
    {
        return EditorWindow.Run($"<div>{Text}</div>", static window =>
        {
            window.Editor.DefaultFontFamily = Sans;
            var sansWidth = FindTextWidth(window);
            window.Editor.DefaultFontFamily = Serif;
            var serifWidth = FindTextWidth(window);
            Assert.True(sansWidth > serifWidth + 5, $"{sansWidth} and {serifWidth}");

            window.Press(Key.A, KeyModifiers.Control);
            window.Editor.Execute(EditCommands.SetFont(Sans));
            Assert.Equal(sansWidth, FindTextWidth(window), 1);
        });
    }

    // The word "serif" is another setting than the default font.
    [Fact]
    public Task SerifKeepsItsFont()
    {
        return EditorWindow.Run($"<div style='font-family: serif'>{Text}</div>", static window =>
        {
            window.Editor.DefaultFontFamily = Serif;
            var width = FindTextWidth(window);
            window.Editor.DefaultFontFamily = Sans;
            Assert.Equal(width, FindTextWidth(window));
            Assert.Equal("serif", window.Editor.State!.Text.Font);
        });
    }

    [Fact]
    public Task StateDistinguishesMissingAndSeveralFonts()
    {
        return EditorWindow.Run("<div>one <span style='font-family: Arial'>two</span></div>", static window =>
        {
            Assert.Null(window.Editor.State!.Text.Font);
            Assert.False(window.Editor.State.Text.HasSeveralFonts);
            window.Press(Key.End);
            Assert.Equal(Sans, window.Editor.State.Text.Font);
            Assert.False(window.Editor.State.Text.HasSeveralFonts);
            window.Press(Key.A, KeyModifiers.Control);
            Assert.Null(window.Editor.State.Text.Font);
            Assert.True(window.Editor.State.Text.HasSeveralFonts);
        });
    }

    private static double FindTextWidth(EditorWindow window)
    {
        window.Update();
        window.Press(Key.Home, KeyModifiers.Control);
        var start = window.Editor.CaretBounds!.Value.X;
        window.Press(Key.End, KeyModifiers.Control);
        return window.Editor.CaretBounds!.Value.X - start;
    }
}
