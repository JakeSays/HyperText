namespace HyperText.Parsing;

// The most likely encoding of a text, or null if even the best one is unknown.
internal sealed class EncodingDetectionResult
{
    public EncodingCandidate? Candidate { get; }

    public EncodingCandidate SecondCandidate { get; }

    public bool IsReliable { get; }

    public EncodingDetectionResult(EncodingCandidate? candidate, EncodingCandidate secondCandidate, bool isReliable)
    {
        Candidate = candidate;
        SecondCandidate = secondCandidate;
        IsReliable = isReliable;
    }
}
