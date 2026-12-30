// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// An identifier assigned a decimal literal.
/// </summary>
/// <remarks>
/// A <see cref="FloatConstant"/> rather than a number, so the value is the same kind of thing here
/// as it is anywhere else a literal is written, and carries its own location.
/// </remarks>
internal sealed class ExtendedAttributeDecimal : ExtendedAttribute
{
    public required FloatConstant Value { get; init; }

    public ExtendedAttributeDecimal()
    {
    }

    [SetsRequiredMembers]
    public ExtendedAttributeDecimal(SourceLocation location, Identifier name, FloatConstant value)
    {
        Location = location;
        Name = name;
        Value = value;
    }
}
