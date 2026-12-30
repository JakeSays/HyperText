using HyperText.Style.Selectors;

namespace HyperText.Layout.Forms;

// The names of the parts of form fields in style sheets. A document can use them after "::".
internal static class PartNames
{
    public const string TextFieldContainer = "-webkit-textfield-decoration-container";
    public const string SearchCancelButton = "-webkit-search-cancel-button";
    public const string SpinButton = "-webkit-inner-spin-button";
    public const string PickerIndicator = "-webkit-calendar-picker-indicator";
    public const string FileButton = FieldPartNames.FileButton;
    public const string SliderContainer = "-webkit-slider-container";
    public const string SliderTrack = "-webkit-slider-runnable-track";
    public const string SliderThumb = "-webkit-slider-thumb";
    public const string ColorContainer = "-webkit-color-swatch-wrapper";
    public const string ColorSwatch = "-webkit-color-swatch";
    public const string ProgressContainer = "-webkit-progress-inner-element";
    public const string ProgressBar = "-webkit-progress-bar";
    public const string ProgressValue = "-webkit-progress-value";
    public const string MeterContainer = "-webkit-meter-inner-element";
    public const string MeterBar = "-webkit-meter-bar";
    public const string MeterGoodValue = "-webkit-meter-optimum-value";
    public const string MeterMiddleValue = "-webkit-meter-suboptimum-value";
    public const string MeterBadValue = "-webkit-meter-even-less-good-value";
    public const string DateEditor = "-webkit-datetime-edit";
    public const string DateParts = "-webkit-datetime-edit-fields-wrapper";

    // Only the style sheet of the browser itself knows this name.
    public const string GroupLabel = "-webkit-optgroup-label";
}
