namespace HyperText.Layout.Fragments;

internal enum LayoutStatus : byte
{
    Success,

    // The layout found the position of the box in its formatting context, and it differs from the
    // assumption. Everything that relied on the assumption has to run again.
    BlockOffsetResolved,

    // The page is too short, and the layout found a better place for the break before that. It has
    // to run again and end there.
    NeedsEarlierBreak,

    // The box hides everything below its end, so its layout has to run again, and ignores the end
    // of the page then.
    DisablesFragmentation,

    // The block does not have more lines than "-webkit-line-clamp" permits, so its layout has to
    // run again to remove the ellipsis.
    DisablesLineClamp,

    // The space below the last line with content is still there, although the property
    // "text-box-trim" removes it. The layout of the block has to run again, because only its end
    // shows which line this is.
    MissesEndTrim,

    // The box has to start over, because there are margins at its end that disappear.
    MissesMarginTrim,

    // A line starts below a floating box that continues on the next page, so the line belongs there
    // too.
    OutOfSpace,
}
