using Xunit;

namespace HyperText.Layout.Tests;

// The boxes in form fields, whose styles a document can change
public sealed class FieldPartTests
{
    private const string Fields = "<input type=range><input type=search value=x><input type=number value=1><input type=date><input type=color><input type=file>"
        + "<input placeholder=x><progress value=0.5></progress><meter value=0.5></meter>";

    // A document can turn a part into something that the field does not expect. The layout still
    // has to work.
    [Theory]
    [InlineData("inline")]
    [InlineData("none")]
    [InlineData("contents")]
    [InlineData("table")]
    [InlineData("table-cell")]
    [InlineData("flex")]
    [InlineData("grid")]
    [InlineData("list-item")]
    [InlineData("inline-block")]
    [InlineData("ruby")]
    public void PartsCanHaveAnyDisplay(string display)
    {
        string[] parts =
        [
            "-webkit-slider-container", "-webkit-slider-runnable-track", "-webkit-slider-thumb", "-webkit-search-cancel-button", "-webkit-inner-spin-button",
            "-webkit-textfield-decoration-container", "-webkit-datetime-edit", "-webkit-datetime-edit-fields-wrapper", "-webkit-datetime-edit-text",
            "-webkit-datetime-edit-year-field", "-webkit-date-and-time-value", "-webkit-calendar-picker-indicator", "-webkit-color-swatch-wrapper", "-webkit-color-swatch",
            "file-selector-button", "placeholder", "-webkit-progress-inner-element", "-webkit-progress-bar", "-webkit-progress-value", "-webkit-meter-inner-element",
            "-webkit-meter-bar", "-webkit-meter-optimum-value",
        ];
        var allRules = "";
        foreach (var part in parts)
        {
            var rule = $"::{part} {{ display: {display} !important; appearance: none }}";
            allRules += rule;
            Assert.NotEmpty(ElementPlaces.Describe($"<style>{rule}</style>{Fields}"));
        }

        Assert.NotEmpty(ElementPlaces.Describe($"<style>{allRules}</style>{Fields}"));
    }
}
