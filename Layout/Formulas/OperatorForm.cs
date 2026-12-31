namespace HyperText.Layout.Formulas;

// Whether an operator is between two other parts, before one, or after one. The sign "-" needs less
// space before a single number, for example.
internal enum OperatorForm
{
    Infix,
    Prefix,
    Postfix,
}
