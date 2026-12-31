namespace HyperText.Parsing;

// What happens to a token after an insertion mode has processed it.
internal enum TokenDisposition
{
    Done,

    // The mode has changed something, and the token is processed again in the mode that applies
    // now.
    Reprocess,
}
