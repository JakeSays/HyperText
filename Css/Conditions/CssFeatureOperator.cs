namespace HyperText.Css.Conditions;

// The sign between a feature and a value. The order is important: the difference between two signs with the same direction is
// at most one.
internal enum CssFeatureOperator : byte
{
    None,
    Equal,
    Less,
    LessOrEqual,
    Greater,
    GreaterOrEqual,
}
