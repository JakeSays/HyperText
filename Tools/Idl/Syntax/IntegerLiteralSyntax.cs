// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// An integer literal, keeping both the value and the base it was written in. The terminal admits
/// decimal, hexadecimal and octal spellings, and which one was used survives here because anything
/// generating code from this has to write the constant back the way it was meant to be read.
/// </summary>
internal sealed class IntegerLiteralSyntax : LiteralSyntax
{
    public required long Value { get; init; }

    public required NumberBase Base { get; init; }

    public IntegerLiteralSyntax()
    {
    }

    [SetsRequiredMembers]
    public IntegerLiteralSyntax(SourceLocation location, long value, NumberBase numberBase)
    {
        Location = location;
        Value = value;
        Base = numberBase;
    }
}
