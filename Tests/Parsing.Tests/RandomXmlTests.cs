using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using HyperText.Fuzzer;
using Xunit;

namespace HyperText.Parsing.Tests;

public sealed class RandomXmlTests
{
    private const int DocumentCount = 10_000;
    private const int MaximumPieceCount = 12;
    private const int MaximumExpandedLength = 5000;

    // With tags for the start of an element. The end tags come from the open elements.
    private static readonly string[] Pieces =
    [
        "<a", "<b", "<p:a", "<q:b", "<template xmlns='http://www.w3.org/1999/xhtml'", "<br xmlns='http://www.w3.org/1999/xhtml'", "text", " ", "\n", "&amp;", "&lt;", "&#65;", "&x;", "&y;",
        "<![CDATA[<d>]]>", "<!--e-->", "<?f g?>", "</",  "</", "</", "</",
    ];

    private static readonly string[] Attributes =
    [
        " c='1'", " d='&x; &#10;'", " p:c='2'", " q:c='3'", " xmlns='urn:1'", " xmlns=''", " xmlns:p='urn:1'", " xmlns:p='urn:2'", " xmlns:q='urn:1'", " xml:lang='en'",
    ];

    private static readonly string[] Declarations =
    [
        "<!ENTITY x 'X'>", "<!ENTITY y '<a>&x;</a>'>", "<!ENTITY x '&y;'>", "<!ENTITY % z '<!ENTITY y \"Z\">'>%z;", "<!ATTLIST a c CDATA 'C'>", "<!ATTLIST a xmlns:p CDATA 'urn:3'>", "<!ELEMENT a ANY>", "<!--h-->",
    ];

    private const string UnusualCharacters = "<>&;'\"/=!?-[]%#: \r\n\0\uD800\uFFFE";

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void EveryInputHasAResult(int seed)
    {
        var random = new Random(seed);
        var validator = new XmlValidator(new XmlParserOptions(1000, MaximumExpandedLength, random.Next(2) == 0), CancellationToken.None);
        for (var i = 0; i < DocumentCount; i++)
        {
            var markup = CreateMarkup(random);
            var problem = validator.FindProblem(markup);
            Assert.True(problem is null, $"{problem} {TokenLog.Escape(markup)}");
        }
    }

    private static string CreateMarkup(Random random)
    {
        var markup = new StringBuilder();
        if (random.Next(2) == 0)
        {
            var declarations = random.GetItems(Declarations, random.Next(4));
            markup.Append("<!DOCTYPE a [").AppendJoin("", declarations).Append("]>");
        }

        var openNames = new Stack<string>();
        markup.Append("<r xmlns:p='urn:1' xmlns:q='urn:2'>");
        openNames.Push("r");
        foreach (var piece in random.GetItems(Pieces, random.Next(MaximumPieceCount)))
        {
            AddPiece(markup, piece, openNames, random);
        }

        while (openNames.TryPop(out var name))
        {
            markup.Append("</").Append(name).Append('>');
        }

        // Half of the documents stay valid, except for attributes that occur twice.
        if (random.Next(2) == 0)
        {
            var character = UnusualCharacters[random.Next(UnusualCharacters.Length)];
            markup.Insert(random.Next(markup.Length), character);
        }

        return markup.ToString();
    }

    private static void AddPiece(StringBuilder markup, string piece, Stack<string> openNames, Random random)
    {
        if (piece is "</")
        {
            if (openNames.Count > 1)
            {
                markup.Append(piece).Append(openNames.Pop()).Append('>');
            }

            return;
        }

        markup.Append(piece);
        var isTag = piece is ['<', not ('!' or '?'), ..];
        if (!isTag)
        {
            return;
        }

        markup.AppendJoin("", random.GetItems(Attributes, random.Next(3)));
        if (random.Next(3) == 0)
        {
            markup.Append("/>");
            return;
        }

        markup.Append('>');
        openNames.Push(piece[1..].Split(' ')[0]);
    }
}
