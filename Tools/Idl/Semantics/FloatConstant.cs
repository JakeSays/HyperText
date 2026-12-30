// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// A decimal, or one of <c>Infinity</c>, <c>-Infinity</c> and <c>NaN</c>. The three non-finite ones
/// are only assignable to an unrestricted type, which validation checks.
/// </summary>
internal sealed class FloatConstant : Constant
{
    public required double Value { get; init; }

    public bool IsFinite => double.IsFinite(Value);

    public FloatConstant()
    {
    }

    [SetsRequiredMembers]
    public FloatConstant(SourceLocation location, double value)
    {
        Location = location;
        Value = value;
    }

    public override string ToString() => Value switch
    {
        double.PositiveInfinity => "Infinity",
        double.NegativeInfinity => "-Infinity",
        _ when double.IsNaN(Value) => "NaN",
        _ => Value.ToString(CultureInfo.InvariantCulture),
    };
}
