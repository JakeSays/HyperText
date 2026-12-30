namespace HyperText.Style.Values;

internal static class StyleChanges
{
    public static StyleChange Max(StyleChange first, StyleChange second)
    {
        return first > second
            ? first
            : second;
    }
}
