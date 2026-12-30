// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// A bare <c>stringifier;</c>, which says the object stringifies without naming what to. The forms
/// that attach to an attribute are an <see cref="AttributeDefinition"/> with
/// <see cref="AttributeDefinition.Stringifier"/> set; the current grammar has no stringifier
/// operation at all.
/// </summary>
internal sealed class StringifierDefinition : MemberDefinition
{
    public StringifierDefinition()
    {
    }

    [SetsRequiredMembers]
    public StringifierDefinition(SourceLocation location,
        ImmutableArray<ExtendedAttribute> extendedAttributes)
    {
        Location = location;
        ExtendedAttributes = extendedAttributes;
    }

    public override string ToString() => "stringifier";
}
