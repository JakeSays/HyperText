using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using HyperText.Dom;

namespace HyperText.Parsing.Tests;

// Reads a configuration in the form that JavaScript uses, such as { "elements": ["div", { "name": "a" }] }.
internal static class SanitizerConfigurationReader
{
    private const string NamespaceProperty = "namespace";

    public static HtmlSanitizerConfiguration Read(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        return new HtmlSanitizerConfiguration(
            ReadList(root, "elements", ReadElementRule),
            ReadList(root, "removeElements", ReadElementName),
            ReadList(root, "replaceWithChildrenElements", ReadElementName),
            ReadList(root, "attributes", ReadAttributeName),
            ReadList(root, "removeAttributes", ReadAttributeName),
            ReadList(root, "processingInstructions", item => ReadText(item, "target")),
            ReadList(root, "removeProcessingInstructions", item => ReadText(item, "target")),
            ReadFlag(root, "comments"),
            ReadFlag(root, "dataAttributes"),
            ReadFlag(root, "javascriptURLs"));
    }

    private static bool? ReadFlag(JsonElement parent, string property)
    {
        return parent.TryGetProperty(property, out var value)
            ? value.GetBoolean()
            : null;
    }

    private static ImmutableList<TItem>? ReadList<TItem>(JsonElement parent, string property, Func<JsonElement, TItem> readItem)
    {
        return parent.ValueKind is JsonValueKind.Object && parent.TryGetProperty(property, out var list)
            ? list.EnumerateArray().Select(readItem).ToImmutableList()
            : null;
    }

    private static SanitizerElement ReadElementRule(JsonElement item)
    {
        var allowedAttributes = ReadList(item, "attributes", ReadAttributeName);
        var removedAttributes = ReadList(item, "removeAttributes", ReadAttributeName);
        return new SanitizerElement(ReadElementName(item), allowedAttributes, removedAttributes);
    }

    private static ElementName ReadElementName(JsonElement item)
    {
        return ElementName.Create(ReadNamespace(item, MarkupNamespace.Html), ReadText(item, "name"));
    }

    private static AttributeName ReadAttributeName(JsonElement item)
    {
        return AttributeName.Create(ReadNamespace(item, MarkupNamespace.None), ReadText(item, "name"));
    }

    // Instead of an object, the item can be just the text. JavaScript converts a number to text.
    private static string ReadText(JsonElement item, string property)
    {
        return item.ValueKind is JsonValueKind.Object
            ? item.GetProperty(property).GetString()!
            : item.ToString();
    }

    private static MarkupNamespace ReadNamespace(JsonElement item, MarkupNamespace defaultNamespace)
    {
        if (item.ValueKind is not JsonValueKind.Object || !item.TryGetProperty(NamespaceProperty, out var address))
        {
            return defaultNamespace;
        }

        return address.GetString() switch
        {
            null => MarkupNamespace.None,
            "http://www.w3.org/1999/xhtml" => MarkupNamespace.Html,
            "http://www.w3.org/2000/svg" => MarkupNamespace.Svg,
            "http://www.w3.org/1998/Math/MathML" => MarkupNamespace.MathMl,
            "http://www.w3.org/1999/xlink" => MarkupNamespace.XLink,
            "http://www.w3.org/XML/1998/namespace" => MarkupNamespace.Xml,
            "http://www.w3.org/2000/xmlns/" => MarkupNamespace.Xmlns,
            var other => throw new ArgumentOutOfRangeException(nameof(item), other, "The namespace is unknown."),
        };
    }
}
