// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Text;
using HyperText.Css.Syntax;
using Xunit;

namespace HyperText.Css.Tests;

public sealed class CssTokenStreamTests
{
    // Each case is the text, the marks and the expected tokens. When the stream is at "<", it goes
    // back to "^" once.
    public static readonly TheoryData<string, string, string> RestoreCases = new()
    {
        { "x y z", "^ <  ", "x x y z" },
        { "x y z", "  ^ <", "x y y z" },
        { "x y z", "   ^<", "x y /**/ z" },
        { "x y z", "^<   ", "x/**/x y z" },
        { "x y z", "^  <", "x y/**/x y z" },

        // The stream goes back when it is at the start of a block.
        { "x y { a b c } z", "  ^ <          ", "x y y { a b c } z" },
        { "x y ( a b c ) z", "  ^ <          ", "x y y ( a b c ) z" },
        { "x y foo( a b c ) z", "  ^ <          ", "x y y foo( a b c ) z" },

        // The stream goes back over a whole block, or to the start of one.
        { "x y { a b c } z w", "  ^           <  ", "x y { a b c } y { a b c } z w" },
        { "x y { a b c } z w", "  ^          <   ", "x y { a b c }y { a b c } z w" },
        { "x y { a b c } z w", "    ^         <   ", "x y { a b c } { a b c } z w" },

        // The block ends together with the text.
        { "x y { a b c ", "  ^         <", "x y { a b c y { a b c " },

        // Both places are in the same block.
        { "x y { a b c } z", "      ^   <    ", "x y { a b a b c } z" },
        { "x y { a b c } z", "     ^     <   ", "x y { a b c a b c } z" },
        { "x y { a b c } z", "     ^      <  ", "x y { a b c /**/ a b c } z" },
        { "x y {([ a b c d", "        ^   <  ", "x y {([ a b a b c d" },
        { "x y {([ a b c d", "        ^     <", "x y {([ a b c a b c d" },
    };

    [Fact]
    public void AnEmptyTextIsAtItsEnd()
    {
        var stream = new CssTokenStream("");
        Assert.Equal(CssTokenKind.EndOfFile, stream.Read().Kind);
        Assert.Equal(CssTokenKind.EndOfFile, stream.Peek().Kind);
        Assert.True(stream.IsAtEnd);
    }

    [Fact]
    public void TokensCanBePeekedAndRead()
    {
        var stream = new CssTokenStream("A 1");
        Assert.False(stream.IsAtEnd);
        Assert.Equal(CssTokenKind.Identifier, stream.Peek().Kind);
        Assert.Equal(CssTokenKind.Identifier, stream.Read().Kind);
        Assert.Equal(CssTokenKind.WhiteSpace, stream.Read().Kind);
        Assert.Equal(CssTokenKind.Number, stream.Read().Kind);
        Assert.True(stream.IsAtEnd);
    }

    [Fact]
    public void WhiteSpaceCanBeSkipped()
    {
        var stream = new CssTokenStream("  A \t\n/**/ B{ ");
        stream.SkipWhiteSpace();
        Assert.Equal("A", stream.ReadAndSkipWhiteSpace().Text.ToString());
        Assert.Equal("B", stream.ReadAndSkipWhiteSpace().Text.ToString());
        Assert.Equal(CssTokenKind.LeftBrace, stream.ReadRawAndSkipWhiteSpace().Kind);
        Assert.True(stream.IsAtEnd);
    }

    [Fact]
    public void AScopeSkipsTheRestOfItsBlock()
    {
        var stream = new CssTokenStream("{B }1");
        using (stream.EnterBlock())
        {
            Assert.Equal(CssTokenKind.Identifier, stream.Read().Kind);
            Assert.False(stream.IsAtEnd);
        }

        Assert.Equal(CssTokenKind.Number, stream.Read().Kind);
    }

    [Fact]
    public void AScopeSkipsTheEndOfItsBlock()
    {
        var stream = new CssTokenStream("{B }1");
        using (stream.EnterBlock())
        {
            Assert.Equal(CssTokenKind.Identifier, stream.Read().Kind);
            Assert.Equal(CssTokenKind.WhiteSpace, stream.Read().Kind);
            Assert.True(stream.IsAtEnd);
        }

        Assert.Equal(CssTokenKind.Number, stream.Read().Kind);
    }

    [Fact]
    public void AScopeSkipsNestedBlocks()
    {
        var stream = new CssTokenStream("{(a)[b{c}]}1");
        using (stream.EnterBlock())
        {
        }

        Assert.Equal(CssTokenKind.Number, stream.Read().Kind);
        stream.Reset("{(a}[)b}1");
        using (stream.EnterBlock())
        {
        }

        Assert.True(stream.IsAtEnd);
    }

    [Fact]
    public void ThePositionIsAfterTheLastToken()
    {
        var stream = new CssTokenStream("ABC 1 {23 }");
        Assert.Equal(0, stream.Position);
        Assert.Equal(CssTokenKind.Identifier, stream.Peek().Kind);
        Assert.Equal(0, stream.Position);
        stream.Read();
        Assert.Equal(3, stream.Position);
        stream.Read();
        Assert.Equal(4, stream.Position);
        stream.ReadAndSkipWhiteSpace();
        Assert.Equal(6, stream.Position);
    }

    [Fact]
    public void TheNextTokenStartsAfterTheComments()
    {
        var stream = new CssTokenStream("ABC/* *//* */1");
        Assert.Equal(0, stream.NextStart);
        stream.Read();
        Assert.Equal(13, stream.NextStart);
        Assert.Equal(3, stream.Position);
    }

    [Fact]
    public void CommentsCanBeSkippedOneByOne()
    {
        var stream = new CssTokenStream("/*a*//*b*/c");
        Assert.True(stream.SkipComment());
        Assert.Equal(5, stream.Position);
        Assert.True(stream.SkipComment());
        Assert.False(stream.SkipComment());
        Assert.Equal(10, stream.Position);
        Assert.Equal("c", stream.Read().Text.ToString());
    }

    [Fact]
    public void TokensAreSkippedUntilAKindIsNext()
    {
        var stream = new CssTokenStream("a b c;d e f");
        stream.SkipUntil(CssTokenKind.Semicolon);
        Assert.Equal(CssTokenKind.Semicolon, stream.Peek().Kind);
        Assert.Equal(5, stream.Position);
        stream.SkipUntil(CssTokenKind.Semicolon);
        Assert.Equal(CssTokenKind.Semicolon, stream.Peek().Kind);
        Assert.Equal(5, stream.Position);
        stream.Read();
        stream.SkipUntil(CssTokenKind.Semicolon, CssTokenKind.Comma);
        Assert.True(stream.IsAtEnd);
        Assert.Equal(11, stream.Position);
    }

    [Fact]
    public void SkippingStopsAtTheEndOfTheBlock()
    {
        var stream = new CssTokenStream("a { a b c } d ;");
        stream.Read();
        stream.Read();
        using (stream.EnterBlock())
        {
            Assert.Equal(CssTokenKind.WhiteSpace, stream.Peek().Kind);
            Assert.Equal(3, stream.Position);
            for (var i = 0; i < 2; i++)
            {
                stream.SkipUntil(CssTokenKind.Semicolon);
                Assert.True(stream.IsAtEnd);
                Assert.Equal(CssTokenKind.RightBrace, stream.Peek().Kind);
                Assert.Equal(10, stream.Position);
            }
        }

        Assert.Equal(CssTokenKind.WhiteSpace, stream.Peek().Kind);
        Assert.Equal(11, stream.Position);
    }

    [Fact]
    public void SkippingPassesWholeBlocks()
    {
        var stream = new CssTokenStream("{23 ; }");
        stream.SkipUntil();
        Assert.True(stream.IsAtEnd);
        stream.Reset("a(;)[;]{;(;};)};b");
        stream.SkipUntil(CssTokenKind.Semicolon);
        Assert.Equal("b", stream.GetText(stream.Position + 1, 1).ToString());
    }

    [Fact]
    public void ABoundaryIsAnEnd()
    {
        var stream = new CssTokenStream("foo:red;bar:blue;asdf");
        for (var i = 0; i < 2; i++)
        {
            using (stream.AddBoundary(CssTokenKind.Semicolon))
            {
                stream.SkipUntil();
                Assert.True(stream.IsAtEnd);
            }

            Assert.False(stream.IsAtEnd);
            Assert.Equal(CssTokenKind.Semicolon, stream.Read().Kind);
        }

        Assert.Equal("asdf", stream.Read().Text.ToString());
        Assert.True(stream.IsAtEnd);
    }

    [Fact]
    public void BoundariesCanBeNested()
    {
        var stream = new CssTokenStream("a:b,c;d:,;e");
        using (stream.AddBoundary(CssTokenKind.Semicolon))
        {
            using (stream.AddBoundary(CssTokenKind.Comma))
            {
                using (stream.AddBoundary(CssTokenKind.Colon))
                {
                    stream.SkipUntil();
                    Assert.True(stream.IsAtEnd);
                }

                Assert.False(stream.IsAtEnd);
                Assert.Equal(CssTokenKind.Colon, stream.Read().Kind);
                stream.SkipUntil();
                Assert.True(stream.IsAtEnd);
            }

            Assert.False(stream.IsAtEnd);
            Assert.Equal(CssTokenKind.Comma, stream.Read().Kind);
            stream.SkipUntil();
            Assert.True(stream.IsAtEnd);
        }

        Assert.False(stream.IsAtEnd);
        Assert.Equal(CssTokenKind.Semicolon, stream.Read().Kind);
        stream.SkipUntil();
        Assert.Equal(CssTokenKind.EndOfFile, stream.Peek().Kind);
    }

    [Fact]
    public void TheFirstBoundaryCounts()
    {
        var stream = new CssTokenStream("a:b|");
        using (stream.AddBoundary(CssTokenKind.Colon))
        {
            using (stream.AddBoundary(CssTokenKind.Semicolon))
            {
                stream.SkipUntil();
                Assert.Equal(CssTokenKind.Colon, stream.Peek().Kind);
                Assert.True(stream.IsAtEnd);
            }

            Assert.True(stream.IsAtEnd);
        }

        Assert.False(stream.IsAtEnd);
    }

    [Fact]
    public void ABoundaryDoesNotApplyInsideOfABlock()
    {
        var stream = new CssTokenStream("a[b;c]d;e");
        using (stream.AddBoundary(CssTokenKind.Semicolon))
        {
            stream.Read();
            using (stream.EnterBlock())
            {
                Assert.Equal("b;c", ReadToEnd(stream));
            }

            Assert.Equal("d", ReadToEnd(stream));
        }
    }

    [Fact]
    public void ABoundaryDoesNotApplyInsideOfATentativeBlock()
    {
        var stream = new CssTokenStream("a[b;c]d;e");
        using (stream.AddBoundary(CssTokenKind.Semicolon))
        {
            stream.Read();
            using (var block = stream.EnterTentativeBlock())
            {
                Assert.Equal("b;c", ReadToEnd(stream));
                Assert.True(block.Complete());

                // The block is over, although the scope still exists.
                Assert.Equal("d", ReadToEnd(stream));
            }

            Assert.True(stream.IsAtEnd);
        }
    }

    [Theory]
    [InlineData("0-32", "0-32 0-33 0-37 0-38", "35-38 32-38")]
    [InlineData("4-32", "0-32", "0-0 2-3 2-4")]
    [InlineData("0-32 40-43 51-55", "0-32 0-33 0-37 0-38 32-41 51-52", "35-38 32-38 43-51 51-51 55-55")]
    [InlineData("", "", "0-32 0-33 0-37 0-38 2-3 2-4 35-38 32-38")]
    public void TextFromAttributesIsKnown(string attributeRanges, string overlapping, string separate)
    {
        const string Source = "url(https://example.com/404.png), 10px, red, auto, blue";
        var stream = new CssTokenStream(Source, 0, CssParserOptions.Default, ParseRanges(attributeRanges));
        foreach (var range in ParseRanges(overlapping))
        {
            Assert.True(stream.ContainsAttributeText(range), $"{range.Start}-{range.End}");
        }

        foreach (var range in ParseRanges(separate))
        {
            Assert.False(stream.ContainsAttributeText(range), $"{range.Start}-{range.End}");
        }
    }

    [Theory]
    [MemberData(nameof(RestoreCases))]
    public void TheStreamCanGoBack(string source, string marks, string expected)
    {
        var target = marks.IndexOf('^', StringComparison.Ordinal);
        var restoreAt = marks.IndexOf('<', StringComparison.Ordinal);
        Assert.Equal(TokenLog.Read(expected), new RestoringReader(source, target, restoreAt).Read());
    }

    [Theory]
    [MemberData(nameof(RestoreCases))]
    public void TheStreamCanGoBackWhileABoundaryExists(string source, string marks, string expected)
    {
        var target = marks.IndexOf('^', StringComparison.Ordinal);
        var restoreAt = marks.IndexOf('<', StringComparison.Ordinal);
        Assert.Equal(TokenLog.Read(expected), new RestoringReader(source, target, restoreAt).ReadWithBoundary(CssTokenKind.Semicolon));
    }

    [Theory]
    [MemberData(nameof(RestoreCases))]
    public void GoingBackToTheSamePlaceDoesNotChangeAnything(string source, string marks, string expected)
    {
        Assert.Equal(marks.Length > 0, expected.Length > 0);
        for (var i = 0; i <= source.Length; i++)
        {
            Assert.Equal(TokenLog.Read(source), new RestoringReader(source, i, i).Read());
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("d")]
    [InlineData("d e")]
    [InlineData("d e ")]
    [InlineData("d e f")]
    public void AnIncompleteBlockIsReadAgain(string beforeRestore)
    {
        var stream = new CssTokenStream("a b c (d e f) g h i");
        ReadTokens(stream, "a b c ");
        using (stream.EnterTentativeBlock())
        {
            ReadTokens(stream, beforeRestore);
        }

        Assert.Equal(CssTokenKind.LeftParenthesis, stream.Peek().Kind);
        Assert.Equal(6, stream.Position);
        using (var block = stream.EnterTentativeBlock())
        {
            ReadTokens(stream, "d e f");
            Assert.True(block.Complete());
        }

        ReadTokens(stream, " g h i");
        Assert.True(stream.IsAtEnd);
    }

    [Theory]
    [InlineData("")]
    [InlineData("d ")]
    [InlineData("d e f")]
    public void ANestedIncompleteBlockIsReadAgain(string beforeRestore)
    {
        var stream = new CssTokenStream("a b [c (d e f) g] h i");
        ReadTokens(stream, "a b ");
        using (stream.EnterTentativeBlock())
        {
            ReadTokens(stream, "c ");
            using (stream.EnterTentativeBlock())
            {
                ReadTokens(stream, beforeRestore);
            }

            Assert.Equal(CssTokenKind.LeftParenthesis, stream.Peek().Kind);
        }

        Assert.Equal(CssTokenKind.LeftBracket, stream.Peek().Kind);
    }

    [Fact]
    public void ABlockIsOnlyCompleteAtItsEnd()
    {
        var stream = new CssTokenStream("(d e f) g");
        using (var block = stream.EnterTentativeBlock())
        {
            Assert.False(block.Complete());
            ReadTokens(stream, "d");
            Assert.False(block.Complete());
            ReadTokens(stream, " e ");
            Assert.False(block.Complete());
            ReadTokens(stream, "f");
            Assert.True(block.Complete());
        }

        ReadTokens(stream, " g");
    }

    [Fact]
    public void ABlockIsCompleteAtTheEndOfTheText()
    {
        var stream = new CssTokenStream("(d e f");
        using (var block = stream.EnterTentativeBlock())
        {
            Assert.False(block.Complete());
            ReadTokens(stream, "d e f");
            Assert.True(block.Complete());
        }

        Assert.Equal(CssTokenKind.EndOfFile, stream.Peek().Kind);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ACompleteBlockCanBeInsideOfAnIncompleteOne(bool isOuterComplete)
    {
        var stream = new CssTokenStream("a b [c (d e f) g] h i");
        ReadTokens(stream, "a b ");
        using (var outer = stream.EnterTentativeBlock())
        {
            ReadTokens(stream, "c ");
            Assert.False(outer.Complete());
            using (var inner = stream.EnterTentativeBlock())
            {
                Assert.False(inner.Complete());
                ReadTokens(stream, "d e f");
                Assert.True(inner.Complete());
            }

            Assert.False(outer.Complete());
            ReadTokens(stream, " g");
            if (isOuterComplete)
            {
                Assert.True(outer.Complete());
            }
        }

        if (isOuterComplete)
        {
            ReadTokens(stream, " h i");
        }
        else
        {
            Assert.Equal(CssTokenKind.LeftBracket, stream.Peek().Kind);
        }
    }

    [Fact]
    public void GoingBackKeepsTheListOfOpenBlocks()
    {
        var stream = new CssTokenStream("a (b c) d) e");
        ReadTokens(stream, "a ");
        using (stream.EnterTentativeBlock())
        {
        }

        using (var block = stream.EnterTentativeBlock())
        {
            ReadTokens(stream, "b c");
            Assert.True(block.Complete());
        }

        // If the first scope had left the block open, this bracket would end it.
        ReadTokens(stream, " d");
        Assert.Equal(CssTokenKind.RightParenthesis, stream.Peek().Kind);
        Assert.Equal(CssBlockKind.None, stream.Peek().BlockKind);
    }

    [Fact]
    public void ABoundaryAppliesAgainAfterAnIncompleteBlock()
    {
        var stream = new CssTokenStream("a (b c ; d e) f; g h");
        ReadTokens(stream, "a ");
        using (stream.AddBoundary(CssTokenKind.Semicolon))
        {
            using (stream.EnterTentativeBlock())
            {
                ReadTokens(stream, "b c ; d");
            }

            Assert.Equal(CssTokenKind.LeftParenthesis, stream.Peek().Kind);
            using (stream.EnterBlock())
            {
            }

            ReadTokens(stream, " f");
            Assert.True(stream.IsAtEnd);
        }
    }

    [Fact]
    public void RangesOfCharactersAreOnlyTokensInTheirScope()
    {
        var stream = new CssTokenStream("u+a u+b u+c");
        Assert.Equal(CssTokenKind.Identifier, stream.Peek().Kind);
        using (stream.AllowUnicodeRanges(true))
        {
            Assert.Equal(CssTokenKind.UnicodeRange, stream.ReadAndSkipWhiteSpace().Kind);
            Assert.Equal(CssTokenKind.UnicodeRange, stream.Peek().Kind);
            using (stream.AllowUnicodeRanges(false))
            {
                Assert.Equal(CssTokenKind.Identifier, stream.Peek().Kind);
            }

            Assert.Equal(0xB, stream.ReadAndSkipWhiteSpace().FirstCodePoint);
        }

        ReadTokens(stream, "u+c");
        Assert.True(stream.IsAtEnd);
    }

    [Fact]
    public void ABlockBeyondTheLimitIsEmpty()
    {
        var stream = new CssTokenStream("(a (b (c) (d)) e) f", 0, new CssParserOptions(2), []);
        for (var round = 0; round < 2; round++)
        {
            var start = stream.Position;
            using (stream.EnterBlock())
            {
                ReadTokens(stream, "a ");
                using (stream.EnterTentativeBlock())
                {
                    ReadTokens(stream, "b ");
                    using (stream.EnterTentativeBlock())
                    {
                        Assert.True(stream.IsAtEnd);
                        Assert.Equal(CssTokenKind.RightParenthesis, stream.Peek().Kind);
                    }

                    Assert.Equal(CssTokenKind.LeftParenthesis, stream.Peek().Kind);
                    using (stream.EnterBlock())
                    {
                        Assert.True(stream.IsAtEnd);
                    }

                    ReadTokens(stream, " ");
                    using (var block = stream.EnterTentativeBlock())
                    {
                        Assert.True(block.Complete());
                    }

                    Assert.True(stream.IsAtEnd);
                }

                using (stream.EnterBlock())
                {
                    ReadTokens(stream, "b ");
                }

                ReadTokens(stream, " e");
                Assert.True(stream.IsAtEnd);
            }

            Assert.Equal(0, start);
            stream.Restore(0);
        }
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    public void ALimitIsAtLeastOne(int maximumBlockDepth, int maximumMathDepth)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CssParserOptions(maximumBlockDepth, maximumMathDepth));
    }

    [Fact]
    public void AStreamCanStartInTheMiddleAndBeUsedAgain()
    {
        var stream = new CssTokenStream("a b c", 2);
        ReadTokens(stream, "b ");
        Assert.Equal(4, stream.Position);
        stream.Reset("(x");
        Assert.Equal(0, stream.Position);
        using (stream.EnterBlock())
        {
            ReadTokens(stream, "x");
        }

        stream.Reset(")");
        Assert.Equal(CssBlockKind.None, stream.Peek().BlockKind);
    }

    private static ImmutableArray<CssSourceRange> ParseRanges(string text)
    {
        var parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var ranges = Array.ConvertAll(parts, part =>
        {
            var separator = part.IndexOf('-', StringComparison.Ordinal);
            return new CssSourceRange(int.Parse(part.AsSpan(0, separator)), int.Parse(part.AsSpan(separator + 1)));
        });
        return [.. ranges];
    }

    private static void ReadTokens(CssTokenStream stream, string expected)
    {
        foreach (var token in TokenLog.ReadAll(new CssTokenizer(expected)))
        {
            Assert.Equal(token, stream.Peek());
            stream.Read();
        }
    }

    private static string ReadToEnd(CssTokenStream stream)
    {
        var output = new StringBuilder();
        while (!stream.IsAtEnd)
        {
            stream.Read().AppendTo(output);
        }

        return output.ToString();
    }
}
