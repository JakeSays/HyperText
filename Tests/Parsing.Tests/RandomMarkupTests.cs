using System;
using Xunit;

namespace HyperText.Parsing.Tests;

public sealed class RandomMarkupTests
{
    private const int DocumentCount = 20_000;
    private const int MaximumPieceCount = 40;

    // Pieces that move the tokenizer between states. Random characters would rarely get past the
    // text states.
    private static readonly string[] Pieces =
    [
        "<", ">", "/", "!", "?", "-", "--", "=", "\"", "'", "&", ";", "#", "]", "]]>", " ", "\n", "\r", "\t", "\0", "x",
        "a", "script", "<script>", "</script>", "<!--", "-->", "<title>", "</title", "<style>", "</style>", "<!DOCTYPE",
        "PUBLIC", "SYSTEM", "<![CDATA[", "<?xml", "<?", "&amp", "&#x41", "&notit;", "\uD800", "\uFFFD", "\u00E9",
    ];

    private static readonly HtmlTokenizerState[] InitialStates =
    [
        HtmlTokenizerState.Data,
        HtmlTokenizerState.RcData,
        HtmlTokenizerState.RawText,
        HtmlTokenizerState.ScriptData,
        HtmlTokenizerState.PlainText,
        HtmlTokenizerState.CDataSection,
    ];

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void EveryInputEndsAndProducesValidTokens(int seed)
    {
        var random = new Random(seed);
        for (var i = 0; i < DocumentCount; i++)
        {
            var pieces = random.GetItems(Pieces, random.Next(MaximumPieceCount));
            var markup = string.Concat(pieces);
            var tokenizer = new HtmlTokenizer(markup, random.Next(2) == 0)
            {
                State = InitialStates[random.Next(InitialStates.Length)],
                AllowCData = random.Next(2) == 0,
                ReplaceNulls = random.Next(2) == 0,
            };
            CheckTokens(tokenizer, markup, random);
        }
    }

    private static void CheckTokens(HtmlTokenizer tokenizer, string markup, Random random)
    {
        // Every token uses at least one character, and one more reports the end.
        var limit = markup.Length + 1;
        var end = 0;
        for (var i = 0; i < limit; i++)
        {
            var token = tokenizer.ReadToken();
            Assert.Equal(end, tokenizer.TokenStart);
            end = tokenizer.TokenEnd;
            if (token.Kind is HtmlTokenKind.EndOfFile)
            {
                Assert.Equal(markup.Length, end);
                return;
            }

            Assert.True(end > tokenizer.TokenStart, TokenLog.Escape(markup));
            CheckToken(token, markup);
            if (token.Kind is HtmlTokenKind.StartTag && random.Next(2) == 0)
            {
                tokenizer.State = InitialStates[random.Next(InitialStates.Length)];
            }
        }

        Assert.Fail($"More than {limit} tokens: {TokenLog.Escape(markup)}");
    }

    private static void CheckToken(HtmlToken token, string markup)
    {
        switch (token.Kind)
        {
            case HtmlTokenKind.StartTag:
            case HtmlTokenKind.EndTag:
                Assert.False(token.Name.IsEmpty, TokenLog.Escape(markup));
                Assert.False(token.Name.ContainsAny(" \n\t\f\r\0/>"), TokenLog.Escape(markup));
                CheckAttributes(token, markup);
                break;
            case HtmlTokenKind.Text:
                Assert.False(token.Data.IsEmpty, TokenLog.Escape(markup));
                Assert.False(token.Data.ContainsAny("\r\0"), TokenLog.Escape(markup));
                break;
            case HtmlTokenKind.Doctype:
            case HtmlTokenKind.Comment:
            case HtmlTokenKind.ProcessingInstruction:
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(token), token.Kind, "The tokenizer does not produce this kind here.");
        }
    }

    private static void CheckAttributes(HtmlToken token, string markup)
    {
        for (var i = 0; i < token.AttributeCount; i++)
        {
            Assert.False(token.GetAttributeName(i).IsEmpty, TokenLog.Escape(markup));
            Assert.False(token.GetAttributeName(i).ContainsAny(" \n\t\f\r\0/>"), TokenLog.Escape(markup));
            Assert.False(token.GetAttributeValue(i).ContainsAny("\r\0"), TokenLog.Escape(markup));
        }
    }
}
