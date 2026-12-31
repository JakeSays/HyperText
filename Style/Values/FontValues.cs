using System;
using System.Collections.Generic;
using System.Linq;
using HyperText.Css;
using HyperText.Css.Values;

namespace HyperText.Style.Values;

// Brings the parts of font properties into their usual order, so that equal fonts have equal
// values.
internal static class FontValues
{
    // The settings of a font, such as "'kern' 1, 'liga' 0". If a tag occurs twice, the last one
    // counts.
    public static CssValue SortSettings(CssValue value)
    {
        if (value is not CssListValue list)
        {
            return value;
        }

        var settings = new SortedDictionary<string, CssValue>(StringComparer.Ordinal);
        foreach (var item in list.Values)
        {
            settings[((CssFontSettingValue)item).Tag] = item;
        }

        return new CssListValue(list.Separator, [.. settings.Values]);
    }

    // The words of a property such as "font-variant-numeric".
    public static CssValue SortVariants(CssValue value)
    {
        return value is CssListValue list
            ? new CssListValue(list.Separator, [.. list.Values.OrderBy(GetRank)])
            : value;
    }

    private static int GetRank(CssValue value)
    {
        var keyword = value switch
        {
            CssKeywordValue word => word.Keyword,
            CssFunctionValue function => function.Name,
            _ => throw new InvalidOperationException($"The value '{value}' is not a variant."),
        };
        switch (keyword)
        {
            case CssValueKeyword.CommonLigatures:
            case CssValueKeyword.NoCommonLigatures:
            case CssValueKeyword.LiningNums:
            case CssValueKeyword.OldstyleNums:
            case CssValueKeyword.Stylistic:
                return 0;
            case CssValueKeyword.DiscretionaryLigatures:
            case CssValueKeyword.NoDiscretionaryLigatures:
            case CssValueKeyword.ProportionalNums:
            case CssValueKeyword.TabularNums:
            case CssValueKeyword.HistoricalForms:
                return 1;
            case CssValueKeyword.HistoricalLigatures:
            case CssValueKeyword.NoHistoricalLigatures:
            case CssValueKeyword.DiagonalFractions:
            case CssValueKeyword.StackedFractions:
            case CssValueKeyword.Swash:
                return 2;
            case CssValueKeyword.Contextual:
            case CssValueKeyword.NoContextual:
            case CssValueKeyword.Ordinal:
            case CssValueKeyword.Ornaments:
                return 3;
            case CssValueKeyword.SlashedZero:
            case CssValueKeyword.Annotation:
            case CssValueKeyword.FullWidth:
            case CssValueKeyword.ProportionalWidth:
                return 4;
            case CssValueKeyword.Styleset:
            case CssValueKeyword.Ruby:
                return 5;
            case CssValueKeyword.CharacterVariant:
                return 6;
            default:
                // The forms of Japanese and Chinese letters come before their width.
                return 0;
        }
    }
}
