using System.Threading.Tasks;
using Avalonia.Input;
using HyperText.Dom.Elements;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Viewer;

// Changing the size of a box with its corner. The corner is 15 pixels wide and high.
public sealed class ResizerFieldTests
{
    private const string Style = "<style>textarea, div { display: block; margin: 0; border: 0; padding: 0; width: 100px; height: 50px }</style>";

    [Fact]
    public Task MouseChangesTextArea()
    {
        return ViewerWindow.Run(Style + "<textarea id=a style='padding: 5px'></textarea>", static window =>
        {
            window.Viewer.InputEnabled = true;

            // The corner stays below the mouse, and the padding is not a part of the size.
            window.PressMouse(105, 55);
            window.MoveMouse(155, 85);
            Assert.Equal("150px", FindSize(window, "width"));
            Assert.Equal("80px", FindSize(window, "height"));
            window.MoveMouse(155, 95);
            window.ReleaseMouse(155, 95);
            window.MoveMouse(300, 300);
            Assert.Equal("90px", FindSize(window, "height"));

            // The user did not press the text, so the field does not have the focus.
            Assert.IsType<BodyElement>(window.Viewer.Document!.FocusedElement);
        });
    }

    [Fact]
    public Task StyleLimitsDirection()
    {
        return ViewerWindow.Run(Style + "<div id=a style='overflow: auto; resize: horizontal'></div>", static window =>
        {
            window.MoveMouse(95, 45);
            Assert.Equal(new Cursor(StandardCursorType.SizeWestEast).ToString(), window.Viewer.Cursor!.ToString());
            window.PressMouse(95, 45);
            window.MoveMouse(75, 95);
            window.ReleaseMouse(75, 95);
            Assert.Equal("80px", FindSize(window, "width"));
            Assert.Null(FindSize(window, "height"));
        });
    }

    [Fact]
    public Task CornerStaysVisible()
    {
        return ViewerWindow.Run(Style + "<textarea id=a></textarea>", static window =>
        {
            window.PressMouse(95, 45);
            window.MoveMouse(0, 0);
            window.ReleaseMouse(0, 0);
            Assert.Equal("15px", FindSize(window, "width"));
            Assert.Equal("15px", FindSize(window, "height"));
        });
    }

    // The value of a property in the attribute "style", or null
    private static string? FindSize(ViewerWindow window, string property)
    {
        var text = window.Viewer.Document!.FindElementById("a")!.GetAttribute("style") ?? "";
        foreach (var declaration in text.Split(';'))
        {
            if (declaration.Split(':') is [var name, var value] && name.Trim() == property)
            {
                return value.Trim();
            }
        }

        return null;
    }
}
