// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// A decimal literal, or one of <c>Infinity</c>, <c>-Infinity</c> and <c>NaN</c>, which the
/// grammar groups with it. Those three arrive as the corresponding <c>double</c> values.
/// </summary>
internal sealed class FloatLiteralSyntax : LiteralSyntax
{
    public required double Value { get; init; }

    public FloatLiteralSyntax()
    {
    }

    [SetsRequiredMembers]
    public FloatLiteralSyntax(SourceLocation location, double value)
    {
        Location = location;
        Value = value;
    }
}
