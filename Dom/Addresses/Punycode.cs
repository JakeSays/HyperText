using System.Collections.Generic;
using System.Text;

namespace HyperText.Dom.Addresses;

// Represents the letters of any language with ASCII characters, as RFC 3492 defines it.
internal static class Punycode
{
    private const int NumberBase = 36;
    private const int MinimumThreshold = 1;
    private const int MaximumThreshold = 26;
    private const int Skew = 38;
    private const int Damp = 700;
    private const int InitialBias = 72;
    private const int InitialCharacter = 128;
    private const int LetterCount = 26;
    private const char Delimiter = '-';

    public static string Encode(string text)
    {
        var characters = new List<int>();
        var output = new StringBuilder();
        foreach (var character in text.EnumerateRunes())
        {
            characters.Add(character.Value);
            if (character.IsAscii)
            {
                output.Append((char)character.Value);
            }
        }

        var basicCount = output.Length;
        var handledCount = basicCount;
        if (basicCount > 0)
        {
            output.Append(Delimiter);
        }

        var current = InitialCharacter;
        var delta = 0L;
        var bias = InitialBias;
        while (handledCount < characters.Count)
        {
            var next = int.MaxValue;
            foreach (var character in characters)
            {
                if (character >= current && character < next)
                {
                    next = character;
                }
            }

            delta += (long)(next - current) * (handledCount + 1);
            current = next;
            foreach (var character in characters)
            {
                if (character < current)
                {
                    delta++;
                }

                if (character != current)
                {
                    continue;
                }

                AppendNumber(output, delta, bias);
                bias = Adapt(delta, handledCount + 1, handledCount == basicCount);
                delta = 0;
                handledCount++;
            }

            delta++;
            current++;
        }

        return output.ToString();
    }

    // The result is false if the text is not valid.
    public static bool Decode(string text, out string decoded)
    {
        decoded = "";
        var characters = new List<int>();
        var position = text.LastIndexOf(Delimiter);
        for (var i = 0; i < position; i++)
        {
            characters.Add(text[i]);
        }

        position++;
        var current = (long)InitialCharacter;
        var index = 0L;
        var bias = InitialBias;
        while (position < text.Length)
        {
            var previousIndex = index;
            var weight = 1L;
            for (var threshold = NumberBase; ; threshold += NumberBase)
            {
                var digit = position < text.Length
                    ? GetDigit(text[position])
                    : NumberBase;
                position++;
                if (digit >= NumberBase)
                {
                    return false;
                }

                index += digit * weight;
                if (index > int.MaxValue)
                {
                    return false;
                }

                var limit = GetThreshold(threshold, bias);
                if (digit < limit)
                {
                    break;
                }

                weight *= NumberBase - limit;
            }

            var count = characters.Count + 1;
            bias = Adapt(index - previousIndex, count, previousIndex == 0);
            current += index / count;
            index %= count;
            if (current > int.MaxValue || !Rune.IsValid((int)current))
            {
                return false;
            }

            characters.Insert((int)index, (int)current);
            index++;
        }

        var output = new StringBuilder();
        foreach (var character in characters)
        {
            output.Append(new Rune(character).ToString());
        }

        decoded = output.ToString();
        return true;
    }

    private static void AppendNumber(StringBuilder output, long number, int bias)
    {
        for (var threshold = NumberBase; ; threshold += NumberBase)
        {
            var limit = GetThreshold(threshold, bias);
            if (number < limit)
            {
                output.Append(GetCharacter((int)number));
                return;
            }

            output.Append(GetCharacter(limit + (int)((number - limit) % (NumberBase - limit))));
            number = (number - limit) / (NumberBase - limit);
        }
    }

    private static int GetThreshold(int position, int bias)
    {
        return int.Clamp(position - bias, MinimumThreshold, MaximumThreshold);
    }

    private static int Adapt(long delta, int count, bool isFirst)
    {
        delta = isFirst
            ? delta / Damp
            : delta / 2;
        delta += delta / count;
        var divisionCount = 0;
        while (delta > (NumberBase - MinimumThreshold) * MaximumThreshold / 2)
        {
            delta /= NumberBase - MinimumThreshold;
            divisionCount += NumberBase;
        }

        return divisionCount + (int)((NumberBase - MinimumThreshold + 1) * delta / (delta + Skew));
    }

    private static char GetCharacter(int digit)
    {
        return digit < LetterCount
            ? (char)('a' + digit)
            : (char)('0' + digit - LetterCount);
    }

    // A character that is not a digit gets a number that is too large.
    private static int GetDigit(char character)
    {
        return character switch
        {
            >= 'a' and <= 'z' => character - 'a',
            >= 'A' and <= 'Z' => character - 'A',
            >= '0' and <= '9' => character - '0' + LetterCount,
            _ => NumberBase,
        };
    }
}
