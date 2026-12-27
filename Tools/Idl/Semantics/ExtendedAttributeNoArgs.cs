// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using Std.Html.Idl.Text;

namespace Std.Html.Idl.Semantics;

/// <summary><c>[Replaceable]</c> — a bare identifier.</summary>
internal sealed class ExtendedAttributeNoArgs : ExtendedAttribute
{
    public ExtendedAttributeNoArgs()
    {
    }

    [SetsRequiredMembers]
    public ExtendedAttributeNoArgs(SourceLocation location, Identifier name)
    {
        Location = location;
        Name = name;
    }
}
