// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// <c>enum Direction { "ltr", "rtl" };</c>. The values are strings and conversion is
/// <c>ToString</c> followed by a membership check, so an enumeration is a string narrowed to a
/// fixed set — but it is a definition here, not a <see cref="StringType"/>.
/// </summary>
internal sealed class EnumDefinition : NamedDefinition
{
    /// <summary>
    /// In declaration order, which is the order a spec lists them in and the order any generated
    /// table should keep. Each keeps its own location so a duplicate is reported where it was
    /// written rather than against the enumeration as a whole.
    /// </summary>
    public required ImmutableArray<StringConstant> Values { get; init; }

    public EnumDefinition()
    {
    }

    [SetsRequiredMembers]
    public EnumDefinition(SourceLocation location, Identifier name,
        ImmutableArray<StringConstant> values)
    {
        Location = location;
        Name = name;
        Values = values;
    }
}
