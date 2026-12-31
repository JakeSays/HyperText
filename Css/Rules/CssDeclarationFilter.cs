// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css.Properties;

namespace HyperText.Css.Rules;

// Removes the declarations of a block that do not have an effect, because another one of the same
// property follows.
internal static class CssDeclarationFilter
{
    // The result contains all normal declarations and then the important ones. An important one has
    // priority over a normal one that follows it.
    public static ImmutableArray<CssDeclaration> Combine(List<CssDeclaration> declarations, int start, bool isQuirksMode)
    {
        var count = declarations.Count - start;
        if (count == 0)
        {
            return [];
        }

        // Chromium does not change the order in this simple case.
        if (!isQuirksMode && (count == 1 || (count == 2 && declarations[start].Property != declarations[start + 1].Property)))
        {
            return [.. declarations[start..]];
        }

        var result = new CssDeclaration[count];
        var next = count;
        var properties = new BitArray(CssProperties.Count);
        var customNames = new HashSet<string>(StringComparer.Ordinal);
        AddReverse(true);
        AddReverse(false);
        return [.. result.AsSpan(next)];

        void AddReverse(bool isImportant)
        {
            for (var i = declarations.Count; i > start; i--)
            {
                var declaration = declarations[i - 1];
                if (declaration.IsImportant != isImportant)
                {
                    continue;
                }

                if (declaration.CustomName is not null)
                {
                    if (!customNames.Add(declaration.CustomName))
                    {
                        continue;
                    }
                }
                else if (properties[(int)declaration.Property])
                {
                    continue;
                }
                else
                {
                    properties[(int)declaration.Property] = true;
                }

                next--;
                result[next] = declaration;
            }
        }
    }
}
