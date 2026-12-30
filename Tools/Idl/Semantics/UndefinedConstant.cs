// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary><c>undefined</c> as a default value, distinct from the type of the same spelling.
/// </summary>
internal sealed class UndefinedConstant : Constant
{
    public UndefinedConstant()
    {
    }

    [SetsRequiredMembers]
    public UndefinedConstant(SourceLocation location)
    {
        Location = location;
    }

    public override string ToString() => "undefined";
}
