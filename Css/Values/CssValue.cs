using System.Collections.Immutable;
using System.Text;

namespace HyperText.Css.Values;

// The value of a property, or a part of it. Values never change after the parser created them.
internal abstract class CssValue
{
    // Whether the value means the same everywhere in a document. A font size of "2em" does not. The
    // initial value of a custom property has to be independent.
    public virtual bool IsIndependent => true;

    // Replaces everything that depends on the element. Lengths are in pixels then, but percentages
    // stay as they are, because only the layout knows what they relate to. The color of the text
    // also stays, so that descendants can inherit the word.
    public virtual CssValue Compute(CssValueContext context)
    {
        return this;
    }

    // Whether two computed values mean the same. Different elements often have equal values from
    // different places.
    public static bool AreEqual(CssValue first, CssValue second)
    {
        return ReferenceEquals(first, second) || (first.GetType() == second.GetType() && HasSameContent(first, second));
    }

    // Computes all values. The result is the same array if nothing changes.
    public static ImmutableArray<CssValue> ComputeAll(ImmutableArray<CssValue> values, CssValueContext context)
    {
        for (var i = 0; i < values.Length; i++)
        {
            if (values[i].Compute(context) == values[i])
            {
                continue;
            }

            var output = ImmutableArray.CreateBuilder<CssValue>(values.Length);
            output.AddRange(values.AsSpan(0, i));
            foreach (var value in values.AsSpan(i..))
            {
                output.Add(value.Compute(context));
            }

            return output.MoveToImmutable();
        }

        return values;
    }

    // Appends the text of the value as the CSS Object Model defines it. The source can look
    // different.
    public abstract void AppendTo(StringBuilder output);

    public override string ToString()
    {
        var output = new StringBuilder();
        AppendTo(output);
        return output.ToString();
    }

    // The frequent kinds of values do not need a text for the comparison.
    private static bool HasSameContent(CssValue first, CssValue second)
    {
        switch (first)
        {
            case CssKeywordValue keyword:
                return keyword.Keyword == ((CssKeywordValue)second).Keyword;
            case CssNumericValue number:
                var otherNumber = (CssNumericValue)second;
                return number.Number.Equals(otherNumber.Number) && number.Unit == otherNumber.Unit;
            case CssFontFamilyValue family:
                return family.Name == ((CssFontFamilyValue)second).Name;
            case CssColorValue color:
                return color.Color == ((CssColorValue)second).Color;
            case CssListValue list:
                return AreEqual(list, (CssListValue)second);
            default:
                return first.ToString() == second.ToString();
        }
    }

    private static bool AreEqual(CssListValue first, CssListValue second)
    {
        if (first.Separator != second.Separator || first.Values.Length != second.Values.Length)
        {
            return false;
        }

        for (var i = 0; i < first.Values.Length; i++)
        {
            if (!AreEqual(first.Values[i], second.Values[i]))
            {
                return false;
            }
        }

        return true;
    }
}
