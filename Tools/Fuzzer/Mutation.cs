namespace HyperText.Fuzzer;

// The ways to change the input.
internal enum Mutation
{
    ChangeByte,
    InsertBytes,
    InsertPiece,
    DeleteRange,
    CopyRange,
    DeletePart,
    CopyPart,
    RepeatRange,
    CutOff,
    Splice,
}
