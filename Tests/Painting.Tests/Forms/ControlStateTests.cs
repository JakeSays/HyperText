using System.Collections.Immutable;
using System.Linq;
using HyperText.Painting.Tests.Boxes;
using HyperText.Style.Selectors;
using Xunit;

namespace HyperText.Painting.Tests.Forms;

// The colors of form fields while the mouse points at them or presses them, and the marks of
// sliders
public sealed class ControlStateTests
{
    private const string Thumb = "-webkit-slider-thumb";
    private const string Track = "-webkit-slider-runnable-track";

    // The colors are those of Chrome's theme.
    [Theory]
    [InlineData("<input id=t type=checkbox checked>", 2, 2, "#0075ff", "#005cc8", "#3793ff")]
    [InlineData("<input id=t type=radio checked>", 6, 6, "#0075ff", "#005cc8", "#3793ff")]
    [InlineData("<input id=t type=checkbox>", 6, 0, "#767676", "#4f4f4f", "#8d8d8d")]
    [InlineData("<button id=t style='width: 40px; height: 20px'></button>", 20, 10, "#efefef", "#e5e5e5", "#f5f5f5")]
    [InlineData("<button id=t style='width: 40px; height: 20px'></button>", 20, 0, "#767676", "#4f4f4f", "#8d8d8d")]
    [InlineData("<input id=t style='width: 40px; height: 20px'>", 20, 0, "#767676", "#4f4f4f", "#8d8d8d")]
    [InlineData("<select id=t style='width: 40px; height: 20px'></select>", 10, 0, "#767676", "#4f4f4f", "#8d8d8d")]
    [InlineData("<progress id=t value=0.5 style='width: 100px; height: 16px'></progress>", 25, 8, "#0075ff", "#005cc8", "#3793ff")]
    [InlineData("<progress id=t value=0.5 style='width: 100px; height: 16px'></progress>", 75, 8, "#efefef", "#e5e5e5", "#f5f5f5")]
    [InlineData("<button id=t style='width: 40px; height: 20px; color-scheme: dark'></button>", 20, 10, "#6b6b6b", "#7b7b7b", "#616161")]
    [InlineData("<input id=t type=checkbox checked style='accent-color: #804040'>", 2, 2, "#804040", "#5b2d2d", "#a55353")]
    [InlineData("<input id=t type=checkbox checked disabled>", 2, 2, "#d1d1d1", "#d1d1d1", "#d1d1d1")]
    public void ColorsDependOnState(string markup, int x, int y, string normal, string hovered, string pressed)
    {
        using var page = new DrawnPage($"<style>input, button, select, progress {{ margin: 0; display: block }}</style>{markup}");
        var target = new PointerTarget(page.GetElement("t"));
        Assert.Equal(normal, page.FindColor(x, y));
        page.ChangePointer(target, null);
        Assert.Equal(hovered, page.FindColor(x, y));
        page.ChangePointer(target, target);
        Assert.Equal(pressed, page.FindColor(x, y));
        page.ChangePointer(null, null);
        Assert.Equal(normal, page.FindColor(x, y));
    }

    // The button of a slider has a state of its own, but the rest of the slider also reacts if the
    // mouse is at the button.
    [Fact]
    public void ButtonOfSliderHasOwnState()
    {
        const int ThumbLeft = 50;
        const int TrackLeft = 80;
        const int Top = 8;
        using var page = new DrawnPage("<input id=t type=range style='margin: 0; display: block; width: 100px'>");
        var slider = page.GetElement("t");
        page.ChangePointer(new PointerTarget(slider, [Track], false), null);
        Assert.Equal("#0075ff", page.FindColor(ThumbLeft, Top));
        Assert.Equal("#e5e5e5", page.FindColor(TrackLeft, Top));
        page.ChangePointer(new PointerTarget(slider, [Thumb, Track], false), null);
        Assert.Equal("#005cc8", page.FindColor(ThumbLeft, Top));
        Assert.Equal("#e5e5e5", page.FindColor(TrackLeft, Top));
    }

    // Only the arrow under the mouse becomes darker. The upper one increases the number.
    [Theory]
    [InlineData(true, "#636363", "#8b8b8b")]
    [InlineData(false, "#8b8b8b", "#636363")]
    public void ArrowUnderMouseIsDarker(bool isAtIncrease, string upper, string lower)
    {
        const string SpinButton = "-webkit-inner-spin-button";
        const string Style = "input { margin: 0; border: 0; padding: 0; display: block; width: 60px; height: 40px } ::-webkit-inner-spin-button { width: 20px; height: 40px }";
        using var page = new DrawnPage($"<style>{Style}</style><input id=t type=number>");
        ImmutableArray<string> parts = [SpinButton];
        page.ChangePointer(new PointerTarget(page.GetElement("t"), parts, isAtIncrease), null);
        Assert.Equal(upper, page.FindColor(50, 10));
        Assert.Equal(lower, page.FindColor(50, 30));
    }

    // Disabled options and those that the slider does not allow lack a mark.
    [Theory]
    [InlineData("", 7, 57, 107)]
    [InlineData("direction: rtl", 107, 57, 7)]
    public void OptionsAreMarksOfSlider(string style, int first, int second, int third)
    {
        const string Options = "<datalist id=l><option value=0><option value=5><option value=10><option value=2.5><option value=4 disabled><option value=20><option value=x></datalist>";
        const int Top = 20;
        const int Length = 116;
        using var page = new DrawnPage($"<input type=range max=10 list=l style='margin: 0; display: block; width: {Length}px; color: #ff0000; {style}'>{Options}");
        var marks = ImmutableArray.CreateBuilder<int>();
        for (var x = 0; x < Length; x++)
        {
            if (page.FindColor(x, Top) == "#ff0000")
            {
                marks.Add(x);
            }
        }

        int[] expectedMarks = [first, second, third];
        Assert.Equal(expectedMarks.Order(), marks);
        Assert.Equal("#ffffff", page.FindColor(first, Top + 2));
    }
}
