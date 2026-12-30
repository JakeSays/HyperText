// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary><c>null</c>. Only assignable where the type admits it — a nullable type, or
/// <c>any</c>.</summary>
internal sealed class NullConstant : Constant
{
    public NullConstant()
    {
    }

    [SetsRequiredMembers]
    public NullConstant(SourceLocation location)
    {
        Location = location;
    }

    public override string ToString() => "null";
}
