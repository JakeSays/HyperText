// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// <c>[ReflectAs="value"]</c> — an identifier assigned a string literal.
/// </summary>
/// <remarks>
/// A <see cref="StringConstant"/> rather than a bare string, matching every other literal in the
/// tree and giving the value a location of its own to be reported against.
/// </remarks>
internal sealed class ExtendedAttributeString : ExtendedAttribute
{
    public required StringConstant Value { get; init; }

    public ExtendedAttributeString()
    {
    }

    [SetsRequiredMembers]
    public ExtendedAttributeString(SourceLocation location, Identifier name, StringConstant value)
    {
        Location = location;
        Name = name;
        Value = value;
    }
}
