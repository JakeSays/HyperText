namespace HyperText.Layout.Flexbox;

// What the distribution of the free space did to an item.
internal enum FlexItemState : byte
{
    Flexible,

    // The item would be smaller than its minimum.
    BelowMinimum,

    // The item would be larger than its maximum.
    AboveMaximum,

    // The size does not change anymore.
    Frozen,
}
