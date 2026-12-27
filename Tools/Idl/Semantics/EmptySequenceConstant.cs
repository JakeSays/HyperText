// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using Std.Html.Idl.Text;

namespace Std.Html.Idl.Semantics;

/// <summary><c>[]</c>. The grammar admits no non-empty sequence default.</summary>
internal sealed class EmptySequenceConstant : Constant
{
    public EmptySequenceConstant()
    {
    }

    [SetsRequiredMembers]
    public EmptySequenceConstant(SourceLocation location)
    {
        Location = location;
    }

    public override string ToString() => "[]";
}
