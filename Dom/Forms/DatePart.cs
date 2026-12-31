namespace HyperText.Dom.Forms;

// The parts of a date or a time that the user changes one by one, from the largest unit to the
// smallest one
internal enum DatePart
{
    Year,
    Month,
    Week,
    Day,

    // From 0 to 23
    Hour,

    // 0 before noon, and 1 after it
    DayHalf,

    // From 1 to 12
    HourOfHalf,
    Minute,
    Second,
    Millisecond,
}
