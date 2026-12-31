using System;
using HyperText.Style.Environment;
using Xunit;

namespace HyperText.Style.Tests;

// The fonts of the system, such as "font: menu"
public sealed class SystemFontTests
{
    private const float Tolerance = 0.001f;

    // Menus have a font of their own on Windows. Everywhere else, only the text of controls is
    // smaller than normal text.
    [Theory]
    [InlineData("menu", true)]
    [InlineData("small-caption", true)]
    [InlineData("status-bar", true)]
    [InlineData("caption", false)]
    [InlineData("icon", false)]
    [InlineData("message-box", false)]
    public void NameChoosesFont(string name, bool isMenu)
    {
        using var document = new StyledDocument($"<p id=x style='font: {name}'>a", environment: new StyleEnvironment(menuFontSize: 11, menuFontFamily: "Tahoma"));
        var font = document.Engine.GetStyle(document.Find("x")).Style.Font;
        var expectedFamily = isMenu
            ? "Tahoma"
            : "Arial";
        var expectedSize = isMenu
            ? 11
            : 16;
        Assert.Equal(expectedFamily, font.FontFamily.ToString());
        Assert.Equal(expectedSize, font.FontSize);
    }

    [Fact]
    public void WindowsHasMenuFont()
    {
        var environment = new StyleEnvironment(fontSize: 20);
        var expectedFamily = OperatingSystem.IsWindows()
            ? "Segoe UI"
            : "Arial";
        var expectedSize = OperatingSystem.IsWindows()
            ? 12
            : 20;
        Assert.Equal(expectedFamily, environment.MenuFontFamily);
        Assert.Equal(expectedSize, environment.MenuFontSize);
    }

    // The text of a button is two points smaller than the text that the user chose.
    [Theory]
    [InlineData(16, 13.333f)]
    [InlineData(20, 17.333f)]
    public void ControlsFollowDefaultSize(float size, float expected)
    {
        using var document = new StyledDocument("<button id=x>a</button>", environment: new StyleEnvironment(fontSize: size));
        Assert.Equal(expected, document.Engine.GetStyle(document.Find("x")).Style.Font.FontSize, Tolerance);
    }
}
