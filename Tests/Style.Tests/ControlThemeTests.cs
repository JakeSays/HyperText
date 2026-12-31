using System.Globalization;
using HyperText.Style.Values;
using Xunit;

namespace HyperText.Style.Tests;

public sealed class ControlThemeTests
{
    // A field only loses its usual look if the style sheet of the document really decides about its
    // background or border.
    [Theory]
    [InlineData("", ControlAppearance.TextField)]
    [InlineData("color: red", ControlAppearance.TextField)]
    [InlineData("background: red", ControlAppearance.None)]
    [InlineData("border-color: red", ControlAppearance.None)]
    [InlineData("background: red; border: 0; all: revert", ControlAppearance.TextField)]
    [InlineData("background: unset", ControlAppearance.None)]
    internal void OwnBoxReplacesUsualLook(string style, ControlAppearance expected)
    {
        using var document = new StyledDocument(string.Create(CultureInfo.InvariantCulture, $"<input id=t style='{style}'>"));

        Assert.Equal(expected, document.Engine.GetStyle(document.Find("t")).Style.Rare.ControlAppearance);
    }
}
