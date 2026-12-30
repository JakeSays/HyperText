// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Syntax;

/// <summary>The grammar's <c>Special</c> prefixes, plus None for a regular operation.</summary>
internal enum SpecialOperation
{
    None,
    Getter,
    Setter,
    Deleter,
}
