namespace HyperText.Layout.Text;

// The sets of rules that the property "line-break" can select
internal enum LineBreakStrictness : byte
{
    Default,
    Loose,
    Normal,
    Strict,
}
