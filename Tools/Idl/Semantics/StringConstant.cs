// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// A string default, quotes removed. Legal as a default but never as a <c>const</c> value — the
/// grammar's <c>ConstValue</c> has no string form.
/// </summary>
internal sealed class StringConstant : Constant
{
    public required string Value { get; init; }

    public StringConstant()
    {
    }

    [SetsRequiredMembers]
    public StringConstant(SourceLocation location, string value)
    {
        Location = location;
        Value = value;
    }

    public override string ToString() => $"\"{Value}\"";
}
