// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// <c>{}</c>. Common on an optional dictionary argument, where it means "use every member's own
/// default".
/// </summary>
internal sealed class EmptyDictionaryConstant : Constant
{
    public EmptyDictionaryConstant()
    {
    }

    [SetsRequiredMembers]
    public EmptyDictionaryConstant(SourceLocation location)
    {
        Location = location;
    }

    public override string ToString() => "{}";
}
