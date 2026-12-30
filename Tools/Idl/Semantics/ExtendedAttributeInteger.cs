// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// An identifier assigned an integer literal.
/// </summary>
/// <remarks>
/// The value is an <see cref="IntegerConstant"/> rather than a number so that it carries the base
/// it was written in, the same as any other constant in the tree. <c>[Foo=0xFF]</c> is legal WebIDL
/// and means something different to a reader than <c>[Foo=255]</c>.
/// </remarks>
internal sealed class ExtendedAttributeInteger : ExtendedAttribute
{
    public required IntegerConstant Value { get; init; }

    public ExtendedAttributeInteger()
    {
    }

    [SetsRequiredMembers]
    public ExtendedAttributeInteger(SourceLocation location, Identifier name,
        IntegerConstant value)
    {
        Location = location;
        Name = name;
        Value = value;
    }
}
