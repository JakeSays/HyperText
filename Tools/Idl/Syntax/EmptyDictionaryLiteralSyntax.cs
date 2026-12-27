// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using Std.Html.Idl.Text;

namespace Std.Html.Idl.Syntax;

/// <summary><c>{}</c>. The grammar admits no other dictionary literal.</summary>
internal sealed class EmptyDictionaryLiteralSyntax : LiteralSyntax
{
    public EmptyDictionaryLiteralSyntax()
    {
    }

    [SetsRequiredMembers]
    public EmptyDictionaryLiteralSyntax(SourceLocation location)
    {
        Location = location;
    }
}
