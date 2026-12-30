// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// An interface mixin. **Not a type** — nothing can be declared as one — which is why it is a
/// <see cref="LocatedSymbol"/> rather than a <see cref="TypeDefinition"/>.
/// </summary>
/// <remarks>
/// It survives analysis even though its members have been copied into every interface that includes
/// it, because a diagnostic needs somewhere to point when two mixins contribute the same name — see
/// <see cref="MemberDefinition.Origin"/>.
/// </remarks>
internal sealed class MixinDefinition : LocatedSymbol
{
    public required Identifier Name { get; init; }

    public required ImmutableArray<MemberDefinition> Members { get; init; }

    public ImmutableArray<SourceLocation> PartialLocations { get; init; } = [];

    public ExtendedAttributeList ExtendedAttributes { get; init; } = ExtendedAttributeList.Empty;

    public MixinDefinition()
    {
    }

    [SetsRequiredMembers]
    public MixinDefinition(SourceLocation location, Identifier name,
        ImmutableArray<MemberDefinition> members)
    {
        Location = location;
        Name = name;
        Members = members;
    }

    public override string ToString() => Name.Text;
}
