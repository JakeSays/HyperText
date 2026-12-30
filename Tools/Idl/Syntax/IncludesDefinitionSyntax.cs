// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// <c>Window includes WindowSessionStorage;</c>. Both sides are names the syntax tree does not
/// resolve; lowering folds the mixin's members into the interface and the statement disappears.
/// </summary>
internal sealed class IncludesDefinitionSyntax : DefinitionSyntax
{
    public required Identifier InterfaceName { get; init; }

    public required Identifier MixinName { get; init; }

    public IncludesDefinitionSyntax()
    {
    }

    [SetsRequiredMembers]
    public IncludesDefinitionSyntax(SourceLocation location, Identifier interfaceName,
        Identifier mixinName, ImmutableArray<ExtendedAttributeSyntax> extendedAttributes)
    {
        Location = location;
        InterfaceName = interfaceName;
        MixinName = mixinName;
        ExtendedAttributes = extendedAttributes;
    }
}
