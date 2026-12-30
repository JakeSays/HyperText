// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// <c>constructor(DOMString type);</c>. A member like any other, and one of the reasons
/// <see cref="MemberDefinition.Name"/> is nullable — nothing says a member must be named.
/// </summary>
internal sealed class ConstructorDefinition : MemberDefinition
{
    public required ImmutableArray<ParameterDefinition> Parameters { get; init; }

    public ConstructorDefinition()
    {
    }

    [SetsRequiredMembers]
    public ConstructorDefinition(SourceLocation location,
        ImmutableArray<ParameterDefinition> parameters,
        ImmutableArray<ExtendedAttribute> extendedAttributes)
    {
        Location = location;
        Parameters = parameters;
        ExtendedAttributes = extendedAttributes;
    }

    public override string ToString() => "constructor";
}
