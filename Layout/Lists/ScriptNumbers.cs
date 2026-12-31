using System.Text;

namespace HyperText.Layout.Lists;

// Writes numbers in scripts with rules of their own, as the standard "CSS Counter Styles" describes
// them.
internal static class ScriptNumbers
{
    private const int Ten = 10;
    private const int Hundred = 100;
    private const int Thousand = 1000;
    private const int TenThousand = 10_000;

    // Chinese and Korean numbers have groups of four digits.
    public static string CreateIdeographic(uint number, IdeographicDigits digits)
    {
        if (number == 0)
        {
            return digits.Digits[..1];
        }

        var text = new StringBuilder();
        var hasSkippedZero = false;
        for (var group = digits.GroupMarks.Length; group >= 0; group--)
        {
            var groupNumber = number / GetPower(TenThousand, group) % TenThousand;
            for (var position = digits.DigitMarks.Length; position >= 0; position--)
            {
                var digit = (int)(groupNumber / GetPower(Ten, position) % Ten);
                if (digit == 0)
                {
                    hasSkippedZero = text.Length > 0;
                    continue;
                }

                // Several zeros in a row appear as a single one, and only between other digits.
                if (hasSkippedZero && !digits.IsKorean)
                {
                    text.Append(digits.Digits[0]);
                }

                hasSkippedZero = false;
                if (digit != 1 || !IsOneOmitted(digits, groupNumber, group, position))
                {
                    text.Append(digits.Digits[digit]);
                }

                if (position > 0)
                {
                    text.Append(digits.DigitMarks[position - 1]);
                }
            }

            if (group > 0 && groupNumber > 0)
            {
                text.Append(digits.GroupMarks[group - 1]);
                if (digits.IsKorean)
                {
                    text.Append(' ');
                }
            }
        }

        return text.ToString().TrimEnd(' ');
    }

    public static string CreateHebrew(uint number)
    {
        const string Zero = "אפס";
        const char ThousandsMark = '׳';
        if (number == 0)
        {
            return Zero;
        }

        var text = new StringBuilder();
        if (number >= Thousand)
        {
            AppendHebrew(text, number / Thousand);
            text.Append(ThousandsMark);
        }

        AppendHebrew(text, number % Thousand);
        return text.ToString();
    }

    // Letters with a mark above them are ten thousand times as large.
    public static string CreateArmenian(uint number, bool isUpperCase)
    {
        const char FirstUpperCase = '\u0531';
        const char FirstLowerCase = '\u0561';
        const char Mark = '\u0302';
        const int LettersPerPosition = 9;
        const int MarkedPosition = 4;
        const int LastPosition = 7;
        var first = isUpperCase
            ? FirstUpperCase
            : FirstLowerCase;
        var text = new StringBuilder();
        for (var position = LastPosition; position >= 0; position--)
        {
            var digit = (int)(number / GetPower(Ten, position) % Ten);
            if (digit == 0)
            {
                continue;
            }

            text.Append((char)(first + (position % MarkedPosition * LettersPerPosition) + digit - 1));
            if (position >= MarkedPosition)
            {
                text.Append(Mark);
            }
        }

        return text.ToString();
    }

    // Pairs of digits, with marks for a hundred and for ten thousand after them in turn
    public static string CreateEthiopic(uint number)
    {
        const string Units = "፩፪፫፬፭፮፯፰፱";
        const string Tens = "፲፳፴፵፶፷፸፹፺";
        const char HundredMark = '፻';
        const char TenThousandMark = '፼';
        const int LastPair = 4;
        if (number < Ten)
        {
            return number == 0
                ? ""
                : Units.Substring((int)number - 1, 1);
        }

        var text = new StringBuilder();
        var isFirst = true;
        for (var pair = LastPair; pair >= 0; pair--)
        {
            var rest = number / GetPower(Hundred, pair);
            if (rest == 0)
            {
                continue;
            }

            // The mark alone already means one hundred.
            var value = (int)(rest % Hundred);
            var isOdd = pair % 2 != 0;
            if (value > 1 || (value == 1 && !isFirst && !isOdd))
            {
                AppendLetter(text, Tens, value / Ten);
                AppendLetter(text, Units, value % Ten);
            }

            isFirst = false;
            if (isOdd && value > 0)
            {
                text.Append(HundredMark);
            }
            else if (!isOdd && pair > 0)
            {
                text.Append(TenThousandMark);
            }
        }

        return text.ToString();
    }

    private static uint GetPower(uint number, int exponent)
    {
        var power = 1u;
        for (var i = 0; i < exponent; i++)
        {
            power *= number;
        }

        return power;
    }

    // Informal Chinese has "ten" instead of "one ten" at the start of a group. Informal Korean only
    // has a "one" at the very end.
    private static bool IsOneOmitted(IdeographicDigits digits, uint groupNumber, int group, int position)
    {
        const int Twenty = 20;
        if (!digits.IsInformal)
        {
            return false;
        }

        return digits.IsKorean
            ? group > 0 || position > 0
            : position == 1 && groupNumber < Twenty;
    }

    private static void AppendHebrew(StringBuilder text, uint number)
    {
        const string Units = "אבגדהוזחט";
        const string Tens = "יכלמנסעפצ";
        const string Hundreds = "קרשת";
        const int LargestHundred = 4;
        const int Nine = 9;
        const int Fifteen = 15;
        const int Sixteen = 16;
        var hundreds = (int)number / Hundred;
        while (hundreds > 0)
        {
            var hundred = int.Min(hundreds, LargestHundred);
            AppendLetter(text, Hundreds, hundred);
            hundreds -= hundred;
        }

        // The usual letters for these two would be a part of the name of God.
        var rest = (int)number % Hundred;
        if (rest is Fifteen or Sixteen)
        {
            AppendLetter(text, Units, Nine);
            AppendLetter(text, Units, rest - Nine);
            return;
        }

        AppendLetter(text, Tens, rest / Ten);
        AppendLetter(text, Units, rest % Ten);
    }

    // Appends the letter for a digit. Zero does not have a letter.
    private static void AppendLetter(StringBuilder text, string letters, int digit)
    {
        if (digit > 0)
        {
            text.Append(letters[digit - 1]);
        }
    }
}
