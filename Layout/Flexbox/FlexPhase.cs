namespace HyperText.Layout.Flexbox;

// What the layout of a flexbox is for.
internal enum FlexPhase
{
    Layout,

    // The smallest and the largest width of a row
    MeasureRow,

    // The same for several columns. Their number depends on the height.
    MeasureColumns,
}
