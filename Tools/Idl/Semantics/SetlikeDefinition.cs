// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// <c>setlike&lt;T&gt;</c>. Declares that the interface behaves as a set, obliging the binding to
/// add <c>size</c>, <c>has</c>, iteration, and — unless <see cref="ReadOnly"/> — <c>add</c>,
/// <c>delete</c> and <c>clear</c>.
/// </summary>
internal sealed class SetlikeDefinition : MemberDefinition
{
    public required TypeReference ValueType { get; init; }

    public bool ReadOnly { get; init; }

    public SetlikeDefinition()
    {
    }

    [SetsRequiredMembers]
    public SetlikeDefinition(SourceLocation location, TypeReference valueType,
        ImmutableArray<ExtendedAttribute> extendedAttributes, bool readOnly)
    {
        Location = location;
        ValueType = valueType;
        ExtendedAttributes = extendedAttributes;
        ReadOnly = readOnly;
    }

    public override string ToString() => "setlike";
}
