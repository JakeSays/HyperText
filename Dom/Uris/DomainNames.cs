using System;
using System.Collections.Generic;
using System.Text;

namespace HyperText.Dom.Uris;

// Converts a domain with letters of any language into the form that the network uses, as Unicode
// Technical Standard 46 defines it. The options are those of the URL Standard. .NET's IdnMapping
// has other rules.
internal static class DomainNames
{
    private const string EncodedPrefix = "xn--";
    private const int NonJoiner = 0x200C;
    private const int Joiner = 0x200D;

    // The result is false if the name is not valid.
    public static bool ConvertToAscii(string domain, out string asciiDomain)
    {
        asciiDomain = AsciiLetters.ToLower(domain);
        if (Ascii.IsValid(domain))
        {
            return true;
        }

        var mapped = new StringBuilder(domain.Length);
        foreach (var character in domain.EnumerateRunes())
        {
            DomainCharacters.Instance.AppendMapped(mapped, character);
        }

        var labels = mapped.ToString().Normalize(NormalizationForm.FormC).Split('.');
        var decodedLabels = new List<string>();
        foreach (var label in labels)
        {
            if (!DecodeLabel(label, out var decoded))
            {
                return false;
            }

            decodedLabels.Add(decoded);
        }

        if (HasRightToLeftCharacter(decodedLabels) && !decodedLabels.TrueForAll(HasValidDirection))
        {
            return false;
        }

        for (var i = 0; i < labels.Length; i++)
        {
            labels[i] = Ascii.IsValid(decodedLabels[i])
                ? decodedLabels[i]
                : EncodedPrefix + Punycode.Encode(decodedLabels[i]);
        }

        asciiDomain = string.Join('.', labels);
        return true;
    }

    // Converts a label that is in the network form already back into its letters, and checks the
    // result.
    private static bool DecodeLabel(string label, out string decoded)
    {
        decoded = label;
        if (label.StartsWith(EncodedPrefix, StringComparison.Ordinal)
            && (!Ascii.IsValid(label) || !Punycode.Decode(label[EncodedPrefix.Length..], out decoded) || Ascii.IsValid(decoded)))
        {
            return false;
        }

        if (!decoded.IsNormalized(NormalizationForm.FormC))
        {
            return false;
        }

        var characters = new List<Rune>(decoded.EnumerateRunes());
        for (var i = 0; i < characters.Count; i++)
        {
            var character = characters[i];
            var isValid = character.Value is NonJoiner or Joiner
                ? IsValidJoiner(characters, i)
                : DomainCharacters.Instance.IsValid(character) && character.Value is not '.';
            if (!isValid || (i == 0 && DomainCharacters.Instance.IsMark(character)))
            {
                return false;
            }
        }

        return true;
    }

    // Joiners are invisible, so they are only allowed where they change the shape of the letters
    // around them.
    private static bool IsValidJoiner(List<Rune> characters, int index)
    {
        if (index > 0 && DomainCharacters.Instance.IsVirama(characters[index - 1]))
        {
            return true;
        }

        return characters[index].Value is NonJoiner && Joins(characters, index, -1, "L") && Joins(characters, index, 1, "R");
    }

    // Looks for the closest letter in one direction. It has to join on both sides or on this one.
    private static bool Joins(List<Rune> characters, int index, int direction, string joiningType)
    {
        for (var i = index + direction; i >= 0 && i < characters.Count; i += direction)
        {
            var type = DomainCharacters.Instance.GetJoiningType(characters[i]);
            if (type is not "T")
            {
                return type is "D" || type == joiningType;
            }
        }

        return false;
    }

    private static bool HasRightToLeftCharacter(List<string> labels)
    {
        foreach (var label in labels)
        {
            foreach (var character in label.EnumerateRunes())
            {
                if (DomainCharacters.Instance.GetBidiClass(character) is "R" or "AL" or "AN")
                {
                    return true;
                }
            }
        }

        return false;
    }

    // The rules of RFC 5893, which keep a name readable next to text of the other direction.
    private static bool HasValidDirection(string label)
    {
        if (label is "")
        {
            return true;
        }

        var classes = new List<string>();
        foreach (var character in label.EnumerateRunes())
        {
            classes.Add(DomainCharacters.Instance.GetBidiClass(character));
        }

        var last = classes.FindLast(item => item is not "NSM");
        switch (classes[0])
        {
            case "R" or "AL":
                return classes.TrueForAll(item => item is "R" or "AL" or "AN" or "EN" or "ES" or "CS" or "ET" or "ON" or "BN" or "NSM")
                    && last is "R" or "AL" or "EN" or "AN"
                    && !(classes.Contains("EN") && classes.Contains("AN"));
            case "L":
                return classes.TrueForAll(item => item is "L" or "EN" or "ES" or "CS" or "ET" or "ON" or "BN" or "NSM")
                    && last is "L" or "EN";
            default:
                return false;
        }
    }
}
