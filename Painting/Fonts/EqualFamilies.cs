// Copyright 2009-2015 Google Inc.
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;

namespace Std.Html.Painting.Fonts;

// Families whose letters have the same sizes. One of them can take the place of another without a change of the layout. The
// list is that of Chromium, so that the same fonts are used on Linux.
internal static class EqualFamilies
{
    private static readonly string[][] Groups =
    [
        ["Arial", "Arimo", "Liberation Sans"],
        ["Times New Roman", "Tinos", "Liberation Serif"],
        ["Courier New", "Cousine", "Liberation Mono"],
        ["Symbol", "Symbol Neu"],
        ["MS PGothic", "\uFF2D\uFF33 \uFF30\u30B4\u30B7\u30C3\u30AF", "Noto Sans CJK JP", "IPAPGothic", "MotoyaG04Gothic"],
        ["MS Gothic", "\uFF2D\uFF33 \u30B4\u30B7\u30C3\u30AF", "Noto Sans Mono CJK JP", "IPAGothic", "MotoyaG04GothicMono"],
        ["MS PMincho", "\uFF2D\uFF33 \uFF30\u660E\u671D", "Noto Serif CJK JP", "IPAPMincho", "MotoyaG04Mincho"],
        ["MS Mincho", "\uFF2D\uFF33 \u660E\u671D", "Noto Serif CJK JP", "IPAMincho", "MotoyaG04MinchoMono"],
        ["Simsun", "\u5B8B\u4F53", "Noto Serif CJK SC", "MSung GB18030", "Song ASC"],
        ["NSimsun", "\u65B0\u5B8B\u4F53", "Noto Serif CJK SC", "MSung GB18030", "N Song ASC"],
        ["Simhei", "\u9ED1\u4F53", "Noto Sans CJK SC", "MYingHeiGB18030", "MYingHeiB5HK"],
        ["PMingLiU", "\u65B0\u7D30\u660E\u9AD4", "Noto Serif CJK TC", "MSung B5HK"],
        ["MingLiU", "\u7D30\u660E\u9AD4", "Noto Serif CJK TC", "MSung B5HK"],
        ["PMingLiU_HKSCS", "\u65B0\u7D30\u660E\u9AD4_HKSCS", "Noto Serif CJK TC", "MSung B5HK"],
        ["MingLiU_HKSCS", "\u7D30\u660E\u9AD4_HKSCS", "Noto Serif CJK TC", "MSung B5HK"],
        ["Cambria", "Caladea"],
        ["Calibri", "Carlito"],
    ];

    // Some families are in several groups, and only their first one counts.
    public static bool AreEqual(string first, string second)
    {
        return FindGroup(first) is { } group && group == FindGroup(second);
    }

    // The other name of a family that nearly every system has under one of two names
    public static string? FindAlternative(string family)
    {
        string[][] pairs = [["Courier", "Courier New"], ["Times", "Times New Roman"], ["Arial", "Helvetica"]];
        foreach (var pair in pairs)
        {
            for (var i = 0; i < pair.Length; i++)
            {
                if (IsSame(pair[i], family))
                {
                    return pair[1 - i];
                }
            }
        }

        return null;
    }

    private static int? FindGroup(string family)
    {
        for (var i = 0; i < Groups.Length; i++)
        {
            foreach (var name in Groups[i])
            {
                if (IsSame(name, family))
                {
                    return i;
                }
            }
        }

        return null;
    }

    private static bool IsSame(string first, string second)
    {
        return string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
    }
}
