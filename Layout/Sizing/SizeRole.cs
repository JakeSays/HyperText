namespace HyperText.Layout.Sizing;

// Which of the three properties a size comes from, such as "min-width", "width" and "max-width". A
// size that depends on something unknown has a different meaning in each of them.
internal enum SizeRole
{
    Minimum,
    Main,
    Maximum,
}
