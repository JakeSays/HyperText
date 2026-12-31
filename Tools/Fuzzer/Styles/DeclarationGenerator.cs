using System;
using System.Collections.Generic;
using System.Text;
using HyperText.Css;
using HyperText.Css.Rules;

namespace HyperText.Fuzzer.Styles;

// Creates rules with random declarations. Every property occurs, and many of the values are valid.
internal sealed class DeclarationGenerator
{
    private const int MaximumDeclarationCount = 20;
    private const int MaximumPartCount = 4;

    // One in this many declarations or parts differs from what is usual.
    private const int ImportantRatio = 6;
    private const int SeparatorRatio = 4;

    private static readonly CssParserContext Context = new(true, false, new CssParserOptions());

    // The words that each property supports, as soon as a case needs them. Two threads can find
    // them at the same time, but the result is the same.
    private readonly string[]?[] _words = new string[CssProperties.Count][];

    public byte[] Create(Random random)
    {
        var output = new StringBuilder("a{");
        var count = random.Next(1, MaximumDeclarationCount + 1);
        for (var i = 0; i < count; i++)
        {
            AppendDeclaration(random, output);
        }

        return Encoding.Latin1.GetBytes(output.Append('}').ToString());
    }

    private void AppendDeclaration(Random random, StringBuilder output)
    {
        var property = (CssPropertyId)random.Next((int)CssProperties.FirstLonghand, CssProperties.Count);
        output.Append(CssProperties.GetName(property)).Append(": ");
        var partCount = random.Next(1, MaximumPartCount + 1);
        for (var i = 0; i < partCount; i++)
        {
            if (i > 0)
            {
                AppendSeparator(random, output);
            }

            AppendPart(random, property, output);
        }

        if (random.Next(ImportantRatio) == 0)
        {
            output.Append(" !important");
        }

        output.Append(';');
    }

    private static void AppendSeparator(Random random, StringBuilder output)
    {
        var separator = random.Next(SeparatorRatio * 2) switch
        {
            0 => " / ",
            1 => ", ",
            _ => " ",
        };
        output.Append(separator);
    }

    private void AppendPart(Random random, CssPropertyId property, StringBuilder output)
    {
        var words = _words[(int)property] ??= FindWords(property);
        if (words.Length > 0 && random.Next(2) == 0)
        {
            output.Append(words[random.Next(words.Length)]);
        }
        else
        {
            var pieces = StylePieces.Format.Pieces;
            output.Append(pieces[random.Next(pieces.Length)]);
        }
    }

    private static string[] FindWords(CssPropertyId property)
    {
        var words = new List<string>();
        for (var i = 0; i < CssValueKeywords.Count; i++)
        {
            var word = CssValueKeywords.GetText((CssValueKeyword)i);
            var parser = new CssRuleParser($"{CssProperties.GetName(property)}: {word}", Context);
            if (!parser.ReadInlineStyle().IsEmpty)
            {
                words.Add(word);
            }
        }

        return [.. words];
    }
}
