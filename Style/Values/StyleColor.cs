using System;
using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Css.Values;

namespace HyperText.Style.Values;

// A computed color. It can depend on the color of the text, which is only known for a certain
// element: a descendant that inherits "currentcolor" can have another one.
internal readonly struct StyleColor : IEquatable<StyleColor>
{
    public static readonly StyleColor Current = new(CssKeywordValue.Create(CssValueKeyword.Currentcolor));

    private readonly CssColor _color;

    // The word "currentcolor" or a function with this word. It is null for a known color.
    public CssValue? Expression { get; }

    public StyleColor(CssColor color)
    {
        _color = color;
    }

    public StyleColor(CssValue expression)
    {
        Expression = expression;
    }

    public CssColor Resolve(CssColor textColor)
    {
        return Expression is null
            ? _color
            : CssColorComputer.FindColor(Expression, textColor) ?? textColor;
    }

    public bool Equals(StyleColor other)
    {
        return Expression == other.Expression && _color == other._color;
    }

    public override bool Equals(object? obj)
    {
        return obj is StyleColor other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(_color, Expression);
    }

    public override string ToString()
    {
        return Expression?.ToString() ?? _color.ToString();
    }

    public static bool operator ==(StyleColor left, StyleColor right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(StyleColor left, StyleColor right)
    {
        return !left.Equals(right);
    }
}
