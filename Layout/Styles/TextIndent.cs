using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Style.Values;

namespace HyperText.Layout.Styles;

// The property "text-indent".
internal readonly struct TextIndent
{
    public StyleLength Length { get; }

    // Whether all lines are indented except those that usually would be.
    public bool IsHanging { get; }

    // Whether the indentation is also for the lines after a forced line break.
    public bool AffectsEachLine { get; }

    private TextIndent(StyleLength length, bool isHanging, bool affectsEachLine)
    {
        Length = length;
        IsHanging = isHanging;
        AffectsEachLine = affectsEachLine;
    }

    public static TextIndent Create(CssValue value)
    {
        if (value is not CssListValue list)
        {
            return new TextIndent(StyleLength.Create(value), false, false);
        }

        var length = StyleLength.Zero;
        var isHanging = false;
        var affectsEachLine = false;
        foreach (var item in list.Values)
        {
            switch (item)
            {
                case CssKeywordValue { Keyword: CssValueKeyword.Hanging }:
                    isHanging = true;
                    break;
                case CssKeywordValue { Keyword: CssValueKeyword.EachLine }:
                    affectsEachLine = true;
                    break;
                default:
                    length = StyleLength.Create(item);
                    break;
            }
        }

        return new TextIndent(length, isHanging, affectsEachLine);
    }

    public bool AppliesTo(bool isFirstLine, bool isAfterForcedBreak)
    {
        var isUsual = isFirstLine || (AffectsEachLine && isAfterForcedBreak);
        return isUsual != IsHanging;
    }
}
