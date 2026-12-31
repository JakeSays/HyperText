namespace HyperText.Layout.Text;

// The bidirectional classes of Unicode.
internal enum BidiClass : byte
{
    // The table does not contain this value. It stands for a character whose class is not known
    // yet.
    Unknown,
    LeftToRight,
    RightToLeft,
    ArabicLetter,
    EuropeanNumber,
    EuropeanSeparator,
    EuropeanTerminator,
    ArabicNumber,
    CommonSeparator,
    NonSpacingMark,
    BoundaryNeutral,
    ParagraphSeparator,
    SegmentSeparator,
    WhiteSpace,
    OtherNeutral,
    LeftToRightEmbedding,
    LeftToRightOverride,
    RightToLeftEmbedding,
    RightToLeftOverride,
    EndOfEmbedding,
    LeftToRightIsolate,
    RightToLeftIsolate,
    FirstStrongIsolate,
    EndOfIsolate,
}
