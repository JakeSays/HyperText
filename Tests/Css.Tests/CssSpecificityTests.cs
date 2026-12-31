// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Linq;
using HyperText.Css.Selectors;
using Xunit;

namespace HyperText.Css.Tests;

public sealed class CssSpecificityTests
{
    [Theory]
    [InlineData("*", "0,0,0")]
    [InlineData("div", "0,0,1")]
    [InlineData("div > *|p ~ |a", "0,0,3")]
    [InlineData(".a", "0,1,0")]
    [InlineData("#a.b.c[d]:hover e::before", "1,4,2")]
    [InlineData(":where(#a, .b)", "0,0,0")]
    [InlineData(":is(#a, .b.c.d) e", "1,0,1")]
    [InlineData(":is()", "0,0,0")]
    [InlineData(".a :is(.b, div.c)", "0,2,1")]
    [InlineData(":is(.e+.f, .g>.b, .h)", "0,2,0")]
    [InlineData(".a+:is(.b+span.f, :is(.c>.e, .g))", "0,3,1")]
    [InlineData("div > :is(div:where(span:where(.b ~ .c)))", "0,0,2")]
    [InlineData(".a :where(.c#d, .e)", "0,1,0")]
    [InlineData(".a :not(.c#d, .e)", "1,2,0")]
    [InlineData(":not(.c + .c + .c, .b + .c:not(span), .b + .c + .e)", "0,3,0")]
    [InlineData(":has(~ div)", "0,0,1")]
    [InlineData(".a :has(.e+.f, .g>.b, .h#i)", "1,2,0")]
    [InlineData(":-webkit-any(#a)", "0,1,0")]
    [InlineData(":host", "0,1,0")]
    [InlineData(":host(div#a.b)", "1,2,1")]
    [InlineData(":host-context(.a)", "0,2,0")]
    [InlineData("::slotted(.a)", "0,1,1")]
    [InlineData("::slotted(*)", "0,0,1")]
    [InlineData("::cue(#a)", "0,0,1")]
    [InlineData("::part(a b)", "0,0,1")]
    [InlineData(":nth-child(2n)", "0,1,0")]
    [InlineData(":nth-child(2n of .a, #b)", "1,1,0")]
    [InlineData(":nth-last-of-type(2n)", "0,1,0")]
    [InlineData("::view-transition-group(*)", "0,0,0")]
    [InlineData("::view-transition-group(*.a)", "0,0,1")]
    [InlineData("::view-transition-group(a)", "0,0,1")]
    [InlineData("::highlight(*)", "0,0,0")]
    [InlineData("::highlight(a)", "0,0,1")]
    [InlineData("::scroll-button(*)", "0,0,1")]
    [InlineData(":scope", "0,1,0")]
    public void ASelectorHasAWeight(string source, string expected)
    {
        Assert.Equal(expected, GetSpecificity(source, CssNestingKind.None, CssSpecificity.Zero));
    }

    // The parent counts whether the selector mentions it or not. The start of a scope only counts
    // if it is mentioned.
    [Theory]
    [InlineData("a", CssNestingKind.Rule, "1,2,4")]
    [InlineData("& a", CssNestingKind.Rule, "1,2,4")]
    [InlineData("&&", CssNestingKind.Rule, "2,4,6")]
    [InlineData(":is(&, #x#y)", CssNestingKind.Rule, "2,0,0")]
    [InlineData("a", CssNestingKind.Scope, "0,0,1")]
    [InlineData(":scope a", CssNestingKind.Scope, "0,1,1")]
    internal void ANestedSelectorIncludesTheWeightOfItsParent(string source, CssNestingKind nestingKind, string expected)
    {
        Assert.Equal(expected, GetSpecificity(source, nestingKind, new CssSpecificity(1, 2, 3)));
    }

    [Fact]
    public void WeightsAreComparedFromTheLeft()
    {
        CssSpecificity[] sorted = [new(0, 0, 1), new(0, 0, 300), new(0, 1, 0), new(0, 1, 1), new(1, 0, 0), new(1, 0, 5), new(2, 0, 0)];
        Assert.Equal(sorted, sorted.Reverse().Order());
        Assert.Equal(new CssSpecificity(2, 0, 0), CssSpecificity.Max(sorted[^1], sorted[0]));
        Assert.True(new CssSpecificity(1, 2, 3) == new CssSpecificity(1, 2, 3));
        Assert.True(new CssSpecificity(1, 2, 3) != new CssSpecificity(1, 2, 4));
    }

    [Fact]
    public void ACountNeverBecomesAPartOfTheNextOne()
    {
        const int Large = int.MaxValue;
        var sum = new CssSpecificity(0, 0, Large) + new CssSpecificity(0, 0, Large);
        Assert.Equal(0, sum.ClassCount);
        Assert.True(sum.CompareTo(new CssSpecificity(0, 1, 0)) < 0);
        Assert.Equal(0, new CssSpecificity(0, Large, 0).IdCount);
    }

    private static string GetSpecificity(string source, CssNestingKind nestingKind, CssSpecificity parentSpecificity)
    {
        var selectors = CssSelectorParser.Parse(source, CssParserContext.Default, new CssNamespaces(), nestingKind);
        return Assert.Single(selectors!.Selectors).GetSpecificity(parentSpecificity).ToString();
    }
}
