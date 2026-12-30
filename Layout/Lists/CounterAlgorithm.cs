namespace HyperText.Layout.Lists;

// The ways to turn a number into the text of a counter.
internal enum CounterAlgorithm : byte
{
    // Repeats the symbols again and again
    Cyclic,

    // Each symbol appears once
    Fixed,
    Numeric,

    // Doubles the symbols, and then triples them
    Symbolic,

    // Counts "z", "aa", "ab" as spreadsheets do
    Alphabetic,

    // Adds up the weights of the symbols, as Roman numerals do
    Additive,

    // The following ones only exist for predefined styles. A style sheet cannot describe them.
    Hebrew,
    LowerArmenian,
    UpperArmenian,
    EthiopicNumeric,
    SimplifiedChineseInformal,
    SimplifiedChineseFormal,
    TraditionalChineseInformal,
    TraditionalChineseFormal,
    KoreanHangulFormal,
    KoreanHanjaInformal,
    KoreanHanjaFormal,
}
