namespace Std.Html.Fuzzer;

// The ways to change a message.
internal enum Mutation
{
    ChangeByte,
    InsertBytes,
    InsertMarkup,
    DeleteRange,
    CopyRange,
    DeleteTag,
    CopyTag,
    RepeatRange,
    CutOff,
    Splice,
}
