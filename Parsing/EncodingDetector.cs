using System;

namespace HyperText.Parsing;

// Guesses the encoding of a text by statistics, with the same result as the detector of Chromium.
internal static class EncodingDetector
{
    // The result is null if browsers do not support the encoding, or if the bytes are not text.
    public static CharacterEncoding? Detect(ReadOnlySpan<byte> text, EncodingHints? hints)
    {
        var candidate = DetectCandidate(text, hints).Candidate;
        return candidate is null
            ? null
            : EncodingCandidateInfo.GetInfo(candidate.Value).Encoding;
    }

    public static EncodingDetectionResult DetectCandidate(ReadOnlySpan<byte> text, EncodingHints? hints)
    {
        return text.IsEmpty
            ? new EncodingDetectionResult(EncodingCandidate.Iso88591, EncodingCandidate.Ascii, true)
            : new EncodingDetection(text, hints, DetectionPass.First).Run();
    }
}
