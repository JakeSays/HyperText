// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// <c>const unsigned short NODE_TYPE = 1;</c>. The type is restricted to a primitive or a name
/// resolving to one, and the value to a boolean, float or integer.
/// </summary>
/// <remarks>
/// A <see cref="TypeReference"/> rather than an <see cref="IdlType"/>, because the type may be
/// written as a name: resolving it while the constant is being built would capture
/// <see cref="Unresolved"/> for anything not yet bound and keep it after the real binding happened.
/// </remarks>
internal sealed class ConstantDefinition : MemberDefinition
{
    public required TypeReference Type { get; init; }

    public required Constant Value { get; init; }

    public ConstantDefinition()
    {
    }

    [SetsRequiredMembers]
    public ConstantDefinition(SourceLocation location, Identifier name, TypeReference type,
        Constant value, ImmutableArray<ExtendedAttribute> extendedAttributes)
    {
        Location = location;
        Name = name;
        Type = type;
        Value = value;
        ExtendedAttributes = extendedAttributes;
    }
}
