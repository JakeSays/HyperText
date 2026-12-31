namespace HyperText.Parsing;

// Which of two related encodings is the better result. The higher one can represent more
// characters.
internal enum CandidateLevel
{
    Undesired,
    Basic,
    Extended,
    Double,
}
