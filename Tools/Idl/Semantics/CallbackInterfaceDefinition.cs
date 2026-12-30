// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// <c>callback interface NodeFilter { … };</c>. Unlike an interface it has no partial form, admits
/// only constants and regular operations, and takes no mixins — so nothing was merged into it and
/// its members are exactly what one file said.
/// </summary>
internal sealed class CallbackInterfaceDefinition : NamedDefinition
{
    public required ImmutableArray<MemberDefinition> Members { get; init; }

    public CallbackInterfaceDefinition()
    {
    }

    [SetsRequiredMembers]
    public CallbackInterfaceDefinition(SourceLocation location, Identifier name,
        ImmutableArray<MemberDefinition> members)
    {
        Location = location;
        Name = name;
        Members = members;
    }
}
