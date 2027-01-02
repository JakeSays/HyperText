namespace HyperText.Fuzzer;

/// <summary>The ways to change the input.</summary>
public enum Mutation
{
    /// <summary>Replaces a single byte.</summary>
    ChangeByte,

    /// <summary>Inserts a few random bytes.</summary>
    InsertBytes,

    /// <summary>Inserts one of the texts with special rules in the language.</summary>
    InsertPiece,

    /// <summary>Deletes a short range at any place.</summary>
    DeleteRange,

    /// <summary>Copies a short range to another place.</summary>
    CopyRange,

    /// <summary>Deletes a part with its start and its end, such as a tag.</summary>
    DeletePart,

    /// <summary>Copies a part with its start and its end to another place.</summary>
    CopyPart,

    /// <summary>Repeats a range or a part many times.</summary>
    RepeatRange,

    /// <summary>Deletes everything after a place.</summary>
    CutOff,

    /// <summary>Replaces the end by the end of another input.</summary>
    Splice,
}
