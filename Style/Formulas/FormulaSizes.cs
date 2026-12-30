using System;
using System.Collections.Immutable;
using HyperText.Css.Values;
using HyperText.Style.Values;

namespace HyperText.Style.Formulas;

// The computed lengths from the attributes of one element in a formula.
internal sealed class FormulaSizes : IEquatable<FormulaSizes>
{
    private static readonly int AttributeCount = Enum.GetValues<FormulaAttribute>().Length;

    private readonly StyleLength?[] _sizes = new StyleLength?[AttributeCount];

    public FormulaSizes(ImmutableArray<FormulaLength> lengths, Func<CssValue, StyleLength> compute)
    {
        foreach (var length in lengths)
        {
            _sizes[(int)length.Attribute] = compute(length.Value);
        }
    }

    // The size, or null if the attribute is missing or not valid.
    public StyleLength? Find(FormulaAttribute attribute)
    {
        return _sizes[(int)attribute];
    }

    public bool Equals(FormulaSizes? other)
    {
        return other is not null && _sizes.AsSpan().SequenceEqual(other._sizes);
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as FormulaSizes);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var size in _sizes)
        {
            hash.Add(size);
        }

        return hash.ToHashCode();
    }
}
