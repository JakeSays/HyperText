using System.Numerics;
using HyperText.Dom.Elements;
using HyperText.Style.Values;
using Xunit;

namespace HyperText.Style.Tests;

// The values of the fields for colors. Most cases are from the published tests, which allow small
// differences.
public sealed class FieldColorTests
{
    private const string LimitedSrgb = "limited-srgb";
    private const string DisplayP3 = "display-p3";

    public static TheoryData<string?, string, string, string, string> Colors => new()
    {
        { "", "#000000", "color(srgb 0 0 0)", "color(display-p3 0 0 0)", "color(display-p3 0 0 0)" },
        { null, "#000000", "color(srgb 0 0 0)", "color(display-p3 0 0 0)", "color(display-p3 0 0 0)" },
        { "#ffffff", "#ffffff", "color(srgb 1 1 1)", "color(display-p3 1 1 1)", "color(display-p3 1 1 1)" },
        { "#ffffff08", "#ffffff", "color(srgb 1 1 1 / 0.031373)", "color(display-p3 1 1 1)", "color(display-p3 1 1 1 / 0.031373)" },
        { "#FFFFFF", "#ffffff", "color(srgb 1 1 1)", "color(display-p3 1 1 1)", "color(display-p3 1 1 1)" },
        {
            "#0F0F0F", "#0f0f0f", "color(srgb 0.058824 0.058824 0.058824)",
            "color(display-p3 0.058824 0.058824 0.058824)", "color(display-p3 0.058824 0.058824 0.058824)"
        },
        { "#fff", "#ffffff", "color(srgb 1 1 1)", "color(display-p3 1 1 1)", "color(display-p3 1 1 1)" },
        { "fffffff", "#000000", "color(srgb 0 0 0)", "color(display-p3 0 0 0)", "color(display-p3 0 0 0)" },
        { "#gggggg", "#000000", "color(srgb 0 0 0)", "color(display-p3 0 0 0)", "color(display-p3 0 0 0)" },
        { "foobar", "#000000", "color(srgb 0 0 0)", "color(display-p3 0 0 0)", "color(display-p3 0 0 0)" },
        { "#ffffff\0", "#000000", "color(srgb 0 0 0)", "color(display-p3 0 0 0)", "color(display-p3 0 0 0)" },
        { "#ffffff;", "#000000", "color(srgb 0 0 0)", "color(display-p3 0 0 0)", "color(display-p3 0 0 0)" },
        { " #ffffff ", "#ffffff", "color(srgb 1 1 1)", "color(display-p3 1 1 1)", "color(display-p3 1 1 1)" },
        {
            "crimson", "#dc143c", "color(srgb 0.862745 0.078431 0.235294)",
            "color(display-p3 0.791711 0.191507 0.257367)", "color(display-p3 0.791711 0.191507 0.257367)"
        },
        {
            "bisque", "#ffe4c4", "color(srgb 1 0.894118 0.768627)",
            "color(display-p3 0.982297 0.8979 0.783276)", "color(display-p3 0.982297 0.8979 0.783276)"
        },
        { "currentColor", "#000000", "color(srgb 0 0 0)", "color(display-p3 0 0 0)", "color(display-p3 0 0 0)" },
        { "transparent", "#000000", "color(srgb 0 0 0 / 0)", "color(display-p3 0 0 0)", "color(display-p3 0 0 0 / 0)" },
        { "inherit", "#000000", "color(srgb 0 0 0)", "color(display-p3 0 0 0)", "color(display-p3 0 0 0)" },
        {
            "rgb(1,1,1)", "#010101", "color(srgb 0.003922 0.003922 0.003922)",
            "color(display-p3 0.003922 0.003922 0.003922)", "color(display-p3 0.003922 0.003922 0.003922)"
        },
        {
            "rgb(1,1,1,0.5)", "#010101", "color(srgb 0.003922 0.003922 0.003922 / 0.501961)",
            "color(display-p3 0.003922 0.003922 0.003922)", "color(display-p3 0.003922 0.003922 0.003922 / 0.501961)"
        },
        { "#FFFFF\U0001F4A9", "#000000", "color(srgb 0 0 0)", "color(display-p3 0 0 0)", "color(display-p3 0 0 0)" },
    };

    [Theory]
    [MemberData(nameof(Colors))]
    public void AttributesSelectForm(string? value, string simple, string transparent, string wide, string wideAndTransparent)
    {
        using var document = new StyledDocument("<input id=a type=color>");
        var field = (InputElement)document.Find("a");
        if (value is not null)
        {
            field.SetAttribute("value", value);
        }

        // The markup keeps the whole color, so a change of the attributes in any order does not
        // lose anything.
        Check(field, false, DisplayP3, wide);
        Check(field, true, DisplayP3, wideAndTransparent);
        Check(field, true, LimitedSrgb, transparent);
        Check(field, false, LimitedSrgb, simple);

        // A value that code has set only contains what the attributes allow.
        field.AllowsTransparency = true;
        field.Value = value ?? "";
        Check(field, true, LimitedSrgb, transparent);
        Check(field, true, DisplayP3, wideAndTransparent);
        Check(field, false, DisplayP3, wide);
        Check(field, true, DisplayP3, wide);
    }

    [Theory]
    [InlineData("", "red", "#ff0000")]
    [InlineData("", "rgb(300 -5 127.6)", "#ff0080")]
    [InlineData("", "hsl(120 100% 50% / 50%)", "#00ff00")]
    [InlineData("", "color-mix(in srgb, red, blue)", "#800080")]
    [InlineData("", "color(display-p3 0 1 0)", "#00ff00")]
    [InlineData("", "light-dark(red, blue)", "#ff0000")]
    [InlineData("", "canvas", "#ffffff")]
    [InlineData("", "red blue", "#000000")]
    [InlineData("", "rgb(1em 0 0)", "#000000")]
    [InlineData("alpha", "#f00c", "color(srgb 1 0 0 / 0.8)")]
    [InlineData("alpha", "blue", "color(srgb 0 0 1)")]
    [InlineData("alpha", "color(srgb 0.5 0 2 / 0.3)", "color(srgb 0.501961 0 1 / 0.3)")]
    [InlineData("alpha", "hwb(90 20% 30% / .3)", "color(srgb 0.45098 0.701961 0.2 / 0.3)")]
    [InlineData("alpha colorspace=display-p3", "hsl(58 52% 95% / 0.177)", "color(display-p3 0.975788 0.974279 0.928615 / 0.176471)")]
    [InlineData("colorspace=DISPLAY-P3", "white", "color(display-p3 1 1 1)")]
    [InlineData("colorspace=other", "white", "#ffffff")]
    [InlineData("alpha colorspace=display-p3", "color(display-p3 3 none .2 / .6)", "color(display-p3 3 0 0.2 / 0.6)")]
    [InlineData("alpha colorspace=display-p3", "color(display-p3 1 1 1 / none)", "color(display-p3 1 1 1 / 0)")]
    public void EveryColorIsPossible(string attributes, string value, string expected)
    {
        using var document = new StyledDocument($"<input id=a type=color {attributes}>");
        var field = (InputElement)document.Find("a");
        field.Value = value;
        Assert.Equal(expected, field.Value);

        // The result is a valid value itself.
        field.Value = expected;
        Assert.Equal(expected, field.Value);
    }

    [Fact]
    public void ResetReturnsToMarkup()
    {
        using var document = new StyledDocument("<form id=f><input id=a type=color alpha value='#ff000080'></form>");
        var field = (InputElement)document.Find("a");
        field.Value = "blue";
        Assert.Equal("color(srgb 0 0 1)", field.Value);
        ((FormElement)document.Find("f")).Reset();
        Assert.Equal("color(srgb 1 0 0 / 0.501961)", field.Value);
        field.Type = "text";
        Assert.Equal("#ff000080", field.Value);
    }

    private static void Check(InputElement field, bool allowsTransparency, string colorSpace, string expected)
    {
        const float Tolerance = 0.0001f;
        field.AllowsTransparency = allowsTransparency;
        field.ColorSpace = colorSpace;
        var value = field.Value;
        Assert.Equal(expected.Split(' ')[0], value.Split(' ')[0]);
        var expectedColor = FieldColors.Find(expected);
        var color = FieldColors.Find(value);
        Assert.NotNull(color);
        Assert.NotNull(expectedColor);
        Assert.Equal(expectedColor.Value.Space, color.Value.Space);
        var differences = Vector3.Abs(expectedColor.Value.Channels - color.Value.Channels);
        Assert.True(Vector3.LessThanOrEqualAll(differences, new Vector3(Tolerance)), $"The value is '{value}' instead of '{expected}'.");
        Assert.Equal(expectedColor.Value.Alpha, color.Value.Alpha, Tolerance);
    }
}
