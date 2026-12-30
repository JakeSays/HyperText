// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// <c>enum Name { "a", "b" };</c>. The values keep their own nodes rather than collapsing to
/// strings, so a duplicate can be reported at the position it was written.
/// </summary>
internal sealed class EnumDefinitionSyntax : DefinitionSyntax
{
    public required Identifier Name { get; init; }

    public required ImmutableArray<StringLiteralSyntax> Values { get; init; }

    public EnumDefinitionSyntax()
    {
    }

    [SetsRequiredMembers]
    public EnumDefinitionSyntax(SourceLocation location, Identifier name,
        ImmutableArray<StringLiteralSyntax> values,
        ImmutableArray<ExtendedAttributeSyntax> extendedAttributes)
    {
        Location = location;
        Name = name;
        Values = values;
        ExtendedAttributes = extendedAttributes;
    }
}
