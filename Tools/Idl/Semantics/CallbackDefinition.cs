// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// <c>callback EventHandler = undefined (Event event);</c> — a callback function type. A type in
/// its own right, so an attribute or argument may be declared as one.
/// </summary>
internal sealed class CallbackDefinition : NamedDefinition
{
    public required TypeReference ReturnType { get; init; }

    public required ImmutableArray<ParameterDefinition> Parameters { get; init; }

    public CallbackDefinition()
    {
    }

    [SetsRequiredMembers]
    public CallbackDefinition(SourceLocation location, Identifier name, TypeReference returnType,
        ImmutableArray<ParameterDefinition> parameters)
    {
        Location = location;
        Name = name;
        ReturnType = returnType;
        Parameters = parameters;
    }
}
