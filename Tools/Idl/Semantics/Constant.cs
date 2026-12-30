// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// A compile-time value: what a <c>const</c> member is set to, and what a dictionary member or
/// optional argument defaults to. The semantic counterpart of <c>LiteralSyntax</c>, so that nothing
/// outside a <c>Location</c> hands a caller anything from <c>HyperText.Idl.Syntax</c>.
/// </summary>
/// <remarks>
/// Wider than the grammar's <c>ConstValue</c>, which admits only booleans, floats and integers. The
/// extra forms — a string, <c>[]</c>, <c>{}</c>, <c>null</c>, <c>undefined</c> — come from
/// <c>DefaultValue</c> and are legal only as defaults, which validation enforces.
/// </remarks>
internal abstract class Constant : Symbol
{
    public required SourceLocation Location { get; init; }
}
