using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace HyperText.Parsing.Tests;

// Reads the test format of html5lib. Its description is in the README of the html5lib tests.
internal static partial class TokenizerTestFile
{
    private const string DataState = "Data state";
    private const string CDataState = "CDATA section state";

    public static List<TokenizerTestCase> Read(string path)
    {
        using var document = JsonDocument.Parse(File.ReadAllBytes(path));
        var cases = new List<TokenizerTestCase>();
        foreach (var group in document.RootElement.EnumerateObject())
        {
            foreach (var test in group.Value.EnumerateArray())
            {
                AddCases(test, cases);
            }
        }

        return cases;
    }

    public static HtmlTokenizerState GetState(string name)
    {
        switch (name)
        {
            case DataState:
                return HtmlTokenizerState.Data;
            case "PLAINTEXT state":
                return HtmlTokenizerState.PlainText;
            case "RCDATA state":
                return HtmlTokenizerState.RcData;
            case "RAWTEXT state":
                return HtmlTokenizerState.RawText;
            case "Script data state":
                return HtmlTokenizerState.ScriptData;
            case CDataState:
                return HtmlTokenizerState.CDataSection;
            default:
                throw new ArgumentOutOfRangeException(nameof(name), name, "This is not a state of the html5lib tests.");
        }
    }

    private static void AddCases(JsonElement test, List<TokenizerTestCase> cases)
    {
        var isDoubleEscaped = test.TryGetProperty("doubleEscaped", out var flag) && flag.GetBoolean();
        var input = GetText(test.GetProperty("input"), isDoubleEscaped);
        var lastStartTag = test.TryGetProperty("lastStartTag", out var tag)
            ? tag.GetString()!
            : "";
        foreach (var state in GetStates(test))
        {
            var expected = DescribeTokens(test.GetProperty("output"), isDoubleEscaped, state);
            var testCase = new TokenizerTestCase(input, state, lastStartTag, expected);
            cases.Add(testCase);
        }
    }

    private static List<string> GetStates(JsonElement test)
    {
        if (!test.TryGetProperty("initialStates", out var states))
        {
            return [DataState];
        }

        var stateNames = new List<string>();
        foreach (var state in states.EnumerateArray())
        {
            stateNames.Add(state.GetString()!);
        }

        return stateNames;
    }

    private static string DescribeTokens(JsonElement tokens, bool isDoubleEscaped, string state)
    {
        var log = new TokenLog();
        foreach (var token in tokens.EnumerateArray())
        {
            var kind = token[0].GetString();
            switch (kind)
            {
                case "DOCTYPE":
                    log.AddDoctype(GetText(token[1], isDoubleEscaped), GetOptionalText(token[2], isDoubleEscaped), GetOptionalText(token[3], isDoubleEscaped), !token[4].GetBoolean());
                    break;
                case "StartTag":
                    log.AddStartTag(GetText(token[1], isDoubleEscaped), GetAttributes(token[2], isDoubleEscaped), token.GetArrayLength() > 3);
                    break;
                case "EndTag":
                    log.AddEndTag(GetText(token[1], isDoubleEscaped));
                    break;
                case "Comment":
                    log.AddComment(GetText(token[1], isDoubleEscaped));
                    break;
                case "ProcessingInstruction":
                    log.AddProcessingInstruction(GetText(token[1], isDoubleEscaped), GetText(token[2], isDoubleEscaped));
                    break;
                case "Character":
                    var text = GetText(token[1], isDoubleEscaped);
                    log.AddText(ApplyNullHandling(text, state));
                    break;
                default:
                    throw new InvalidDataException($"'{kind}' is not a token of the html5lib tests.");
            }
        }

        return log.ToString();
    }

    // The standard passes NULs in body text and CDATA sections on to the tree builder, which drops
    // or replaces them. In Blink the tokenizer already does that, with the same result.
    private static string ApplyNullHandling(string text, string state)
    {
        switch (state)
        {
            case DataState:
                return text.Replace("\0", "", StringComparison.Ordinal);
            case CDataState:
                return text.Replace('\0', HtmlTokenizer.ReplacementCharacter);
            default:
                return text;
        }
    }

    private static SortedDictionary<string, string> GetAttributes(JsonElement element, bool isDoubleEscaped)
    {
        var attributes = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var attribute in element.EnumerateObject())
        {
            var name = Unescape(attribute.Name, isDoubleEscaped);
            attributes.Add(name, GetText(attribute.Value, isDoubleEscaped));
        }

        return attributes;
    }

    private static string? GetOptionalText(JsonElement element, bool isDoubleEscaped)
    {
        return element.ValueKind is JsonValueKind.Null
            ? null
            : GetText(element, isDoubleEscaped);
    }

    // A doctype that lacks a name has null here, and the tokenizer reports an empty name for it.
    private static string GetText(JsonElement element, bool isDoubleEscaped)
    {
        return Unescape(element.GetString() ?? "", isDoubleEscaped);
    }

    private static string Unescape(string text, bool isDoubleEscaped)
    {
        return isDoubleEscaped
            ? EscapePattern.Replace(text, match => ((char)ushort.Parse(match.ValueSpan[2..], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture)).ToString())
            : text;
    }

    [GeneratedRegex(@"\\u[0-9A-Fa-f]{4}")]
    private static partial Regex EscapePattern { get; }
}
