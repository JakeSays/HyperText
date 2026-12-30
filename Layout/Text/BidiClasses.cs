using System.IO;
using System.Text;
using HyperText.Dom.Addresses;

namespace HyperText.Layout.Text;

// Finds the bidirectional class of a character.
internal static class BidiClasses
{
    // The results for the characters below U+10000. Threads may look one up twice.
    private static readonly BidiClass[] Cache = new BidiClass[char.MaxValue + 1];

    public static BidiClass Find(int character)
    {
        if (character > char.MaxValue)
        {
            return Parse(DomainCharacters.Instance.GetBidiClass(new Rune(character)));
        }

        if (char.IsSurrogate((char)character))
        {
            return BidiClass.LeftToRight;
        }

        if (Cache[character] is BidiClass.Unknown)
        {
            Cache[character] = Parse(DomainCharacters.Instance.GetBidiClass(new Rune(character)));
        }

        return Cache[character];
    }

    private static BidiClass Parse(string abbreviation)
    {
        return abbreviation switch
        {
            "L" => BidiClass.LeftToRight,
            "R" => BidiClass.RightToLeft,
            "AL" => BidiClass.ArabicLetter,
            "EN" => BidiClass.EuropeanNumber,
            "ES" => BidiClass.EuropeanSeparator,
            "ET" => BidiClass.EuropeanTerminator,
            "AN" => BidiClass.ArabicNumber,
            "CS" => BidiClass.CommonSeparator,
            "NSM" => BidiClass.NonSpacingMark,
            "BN" => BidiClass.BoundaryNeutral,
            "B" => BidiClass.ParagraphSeparator,
            "S" => BidiClass.SegmentSeparator,
            "WS" => BidiClass.WhiteSpace,
            "ON" => BidiClass.OtherNeutral,
            "LRE" => BidiClass.LeftToRightEmbedding,
            "LRO" => BidiClass.LeftToRightOverride,
            "RLE" => BidiClass.RightToLeftEmbedding,
            "RLO" => BidiClass.RightToLeftOverride,
            "PDF" => BidiClass.EndOfEmbedding,
            "LRI" => BidiClass.LeftToRightIsolate,
            "RLI" => BidiClass.RightToLeftIsolate,
            "FSI" => BidiClass.FirstStrongIsolate,
            "PDI" => BidiClass.EndOfIsolate,
            _ => throw new InvalidDataException($"The class '{abbreviation}' is not defined."),
        };
    }
}
