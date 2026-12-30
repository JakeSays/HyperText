// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// An integer constant, and the base it was written in.
/// </summary>
/// <remarks>
/// The base is kept because the value alone does not say what the constant means to a reader:
/// <c>NodeFilter.SHOW_ELEMENT</c> is written <c>0x1</c> and belongs beside <c>0x2</c> and
/// <c>0x4</c>, not rendered as <c>1</c>.
/// </remarks>
internal sealed class IntegerConstant : Constant
{
    public required long Value { get; init; }

    public required NumberBase Base { get; init; }

    public IntegerConstant()
    {
    }

    [SetsRequiredMembers]
    public IntegerConstant(SourceLocation location, long value, NumberBase numberBase)
    {
        Location = location;
        Value = value;
        Base = numberBase;
    }

    /// <summary>
    /// The value in the base it was written in. Not necessarily the original text: a hexadecimal
    /// literal loses any zero padding, so <c>0x02</c> comes back as <c>0x2</c>.
    /// </summary>
    public override string ToString() => Base switch
    {
        NumberBase.Hexadecimal => Format("0x", 16),
        NumberBase.Octal => Format("0", 8),
        _ => Value.ToString(CultureInfo.InvariantCulture),
    };

    private string Format(string prefix, int radix)
    {
        var magnitude = Math.Abs(Value);
        var digits = radix == 16
            ? magnitude.ToString("X", CultureInfo.InvariantCulture)
            : Convert.ToString(magnitude, radix);

        return Value < 0
            ? $"-{prefix}{digits}"
            : $"{prefix}{digits}";
    }
}
