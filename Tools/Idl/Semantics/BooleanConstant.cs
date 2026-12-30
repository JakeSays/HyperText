// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary><c>true</c> or <c>false</c>.</summary>
internal sealed class BooleanConstant : Constant
{
    public required bool Value { get; init; }

    public BooleanConstant()
    {
    }

    [SetsRequiredMembers]
    public BooleanConstant(SourceLocation location, bool value)
    {
        Location = location;
        Value = value;
    }

    public override string ToString() => Value
        ? "true"
        : "false";
}
