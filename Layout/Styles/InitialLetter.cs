using System;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Styles;

// The property "initial-letter" of the first letter of a block. See
// https://drafts.csswg.org/css-inline-3/#sizing-drop-initials.
internal readonly struct InitialLetter
{
    // The height of the letter, as a number of lines
    public float Size { get; }

    // The number of lines beside the letter. If the letter is higher, the rest is above the first
    // line.
    public int Sink { get; }

    private InitialLetter(float size, int sink)
    {
        Size = size;
        Sink = sink;
    }

    // Returns null for a letter with the usual size.
    public static InitialLetter? Find(ComputedStyle style)
    {
        switch (style.Rare.InitialLetter)
        {
            case CssKeywordValue:
                return null;
            case CssListValue { Values: [var size, CssKeywordValue { Keyword: CssValueKeyword.Raise }] }:
                return new InitialLetter(GetNumber(size), 1);
            case CssListValue { Values: [var size, CssKeywordValue { Keyword: CssValueKeyword.Drop }] }:
                return Create(size);
            case CssListValue { Values: [var size, var sink] }:
                return new InitialLetter(GetNumber(size), Math.Max((int)GetNumber(sink), 1));
            case CssListValue { Values: [var size] }:
                return Create(size);
            case var size:
                return Create(size);
        }
    }

    // The letter fills complete lines from the first one on.
    private static InitialLetter Create(CssValue size)
    {
        var number = GetNumber(size);
        return new InitialLetter(number, (int)number);
    }

    // The result of a calculation can be less than one line.
    private static float GetNumber(CssValue value)
    {
        return MathF.Max(StyleLength.Create(value).Number, 1);
    }
}
