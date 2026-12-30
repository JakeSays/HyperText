using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace HyperText.Dom.Addresses;

// What the Unicode standard says about the characters of a domain. The data is only read when the first address with such a
// domain appears.
internal sealed class DomainCharacters
{
    private const string ResourceName = "DomainCharacters.txt";
    private const char CommentMark = '#';
    private const char DisallowedKind = 'D';
    private const char IgnoredKind = 'I';
    private const char ReplacedKind = 'M';
    private const char ShiftedKind = 'S';
    private const char BidiKind = 'B';
    private const char JoiningKind = 'J';
    private const char MarkKind = 'K';
    private const char ViramaKind = 'V';
    private const string DefaultBidiClass = "L";
    private const string DefaultJoiningType = "U";

    private static readonly Lazy<DomainCharacters> LazyInstance = new(() => new DomainCharacters());

    private readonly CharacterRange[] _mappings;
    private readonly CharacterRange[] _bidiClasses;
    private readonly CharacterRange[] _joiningTypes;
    private readonly CharacterRange[] _marks;
    private readonly CharacterRange[] _viramas;

    public static DomainCharacters Instance => LazyInstance.Value;

    private DomainCharacters()
    {
        var ranges = ReadRanges().ToLookup(range => range.Kind);
        _mappings = [.. ranges[DisallowedKind].Concat(ranges[IgnoredKind]).Concat(ranges[ReplacedKind]).Concat(ranges[ShiftedKind]).OrderBy(range => range.First)];
        _bidiClasses = [.. ranges[BidiKind]];
        _joiningTypes = [.. ranges[JoiningKind]];
        _marks = [.. ranges[MarkKind]];
        _viramas = [.. ranges[ViramaKind]];
    }

    // Adds the replacement of this character. A character that is not allowed stays, and the check of the finished label
    // finds it.
    public void AppendMapped(StringBuilder output, Rune character)
    {
        if (!Find(_mappings, character, out var range))
        {
            output.Append(character.ToString());
            return;
        }

        switch (range.Kind)
        {
            case DisallowedKind:
                output.Append(character.ToString());
                break;
            case IgnoredKind:
                break;
            case ReplacedKind:
                foreach (var number in range.Value.Split(' '))
                {
                    output.Append(new Rune(ParseNumber(number)).ToString());
                }

                break;
            case ShiftedKind:
                output.Append(new Rune(character.Value + ParseDistance(range.Value)).ToString());
                break;
            default:
                throw new InvalidOperationException("The kind of character range is not defined.");
        }
    }

    // Whether the character can be in a finished label. Those that have a replacement cannot.
    public bool IsValid(Rune character)
    {
        return !Find(_mappings, character, out _);
    }

    // The class of the Unicode algorithm for text in both directions, such as "R" or "EN".
    public string GetBidiClass(Rune character)
    {
        return Find(_bidiClasses, character, out var range)
            ? range.Value
            : DefaultBidiClass;
    }

    // How the character connects with its neighbors, such as "D" for both sides.
    public string GetJoiningType(Rune character)
    {
        return Find(_joiningTypes, character, out var range)
            ? range.Value
            : DefaultJoiningType;
    }

    public bool IsMark(Rune character)
    {
        return Find(_marks, character, out _);
    }

    // The sign that removes the vowel of an Indic letter.
    public bool IsVirama(Rune character)
    {
        return Find(_viramas, character, out _);
    }

    private static List<CharacterRange> ReadRanges()
    {
        using var stream = typeof(DomainCharacters).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The resource {ResourceName} is missing.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        var ranges = new List<CharacterRange>();
        while (reader.ReadLine() is { } line)
        {
            if (line is "" or [CommentMark, ..])
            {
                continue;
            }

            // The value can contain spaces itself.
            var fields = line.Split(' ', 4);
            var value = fields.Length > 3
                ? fields[3]
                : "";
            ranges.Add(new CharacterRange(ParseNumber(fields[1]), ParseNumber(fields[2]), fields[0][0], value));
        }

        return ranges;
    }

    private static int ParseNumber(string text)
    {
        return int.Parse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
    }

    private static int ParseDistance(string text)
    {
        return text.StartsWith('-')
            ? -ParseNumber(text[1..])
            : ParseNumber(text);
    }

    private static bool Find(CharacterRange[] ranges, Rune character, out CharacterRange found)
    {
        var low = 0;
        var high = ranges.Length - 1;
        while (low <= high)
        {
            var middle = (low + high) / 2;
            found = ranges[middle];
            if (character.Value < found.First)
            {
                high = middle - 1;
            }
            else if (character.Value > found.Last)
            {
                low = middle + 1;
            }
            else
            {
                return true;
            }
        }

        found = default;
        return false;
    }
}
