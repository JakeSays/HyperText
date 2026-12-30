namespace HyperText.Style.Formulas;

// The attributes of formulas that contain a length and are not the same as a property of CSS.
internal enum FormulaAttribute
{
    // The thickness of the line in a fraction
    LineThickness,

    // The space before and after an operator, or before the content of a "mpadded" element
    LeadingSpace,
    TrailingSpace,

    // The limits for an operator that grows with the formula around it
    MinimumSize,
    MaximumSize,

    // The sizes above and below the baseline
    Height,
    Depth,

    // How far the content of a "mpadded" element moves up
    VerticalOffset,
}
