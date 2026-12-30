using System;
using System.Collections.Frozen;
using System.Collections.Generic;

namespace HyperText.Dom.XPath;

// How a function is called, and what kind of value it has.
internal sealed class XPathFunctionDefinition
{
    private static readonly FrozenDictionary<string, XPathFunctionDefinition> Definitions = CreateDefinitions();

    public XPathFunction Function { get; }

    public XPathResultKind Kind { get; }

    public int MinimumArgumentCount { get; }

    public int MaximumArgumentCount { get; }

    // Whether the argument has to be a list of nodes, instead of any value that is converted.
    public bool RequiresNodes => Function is XPathFunction.Count or XPathFunction.LocalName or XPathFunction.Name or XPathFunction.NamespaceUri or XPathFunction.Sum;

    // Whether the context node replaces a missing argument.
    public bool UsesContextNode => MinimumArgumentCount == 0 && MaximumArgumentCount == 1;

    private XPathFunctionDefinition(XPathFunction function, XPathResultKind kind, int minimumArgumentCount, int maximumArgumentCount)
    {
        Function = function;
        Kind = kind;
        MinimumArgumentCount = minimumArgumentCount;
        MaximumArgumentCount = maximumArgumentCount;
    }

    public static XPathFunctionDefinition? Find(string name)
    {
        return Definitions.GetValueOrDefault(name);
    }

    private static FrozenDictionary<string, XPathFunctionDefinition> CreateDefinitions()
    {
        var definitions = new Dictionary<string, XPathFunctionDefinition>(StringComparer.Ordinal)
        {
            ["boolean"] = new(XPathFunction.Boolean, XPathResultKind.Boolean, 1, 1),
            ["ceiling"] = new(XPathFunction.Ceiling, XPathResultKind.Number, 1, 1),
            ["concat"] = new(XPathFunction.Concat, XPathResultKind.Text, 2, int.MaxValue),
            ["contains"] = new(XPathFunction.Contains, XPathResultKind.Boolean, 2, 2),
            ["count"] = new(XPathFunction.Count, XPathResultKind.Number, 1, 1),
            ["false"] = new(XPathFunction.False, XPathResultKind.Boolean, 0, 0),
            ["floor"] = new(XPathFunction.Floor, XPathResultKind.Number, 1, 1),
            ["id"] = new(XPathFunction.Id, XPathResultKind.Nodes, 1, 1),
            ["lang"] = new(XPathFunction.Lang, XPathResultKind.Boolean, 1, 1),
            ["last"] = new(XPathFunction.Last, XPathResultKind.Number, 0, 0),
            ["local-name"] = new(XPathFunction.LocalName, XPathResultKind.Text, 0, 1),
            ["name"] = new(XPathFunction.Name, XPathResultKind.Text, 0, 1),
            ["namespace-uri"] = new(XPathFunction.NamespaceUri, XPathResultKind.Text, 0, 1),
            ["normalize-space"] = new(XPathFunction.NormalizeSpace, XPathResultKind.Text, 0, 1),
            ["not"] = new(XPathFunction.Not, XPathResultKind.Boolean, 1, 1),
            ["number"] = new(XPathFunction.Number, XPathResultKind.Number, 0, 1),
            ["position"] = new(XPathFunction.Position, XPathResultKind.Number, 0, 0),
            ["round"] = new(XPathFunction.Round, XPathResultKind.Number, 1, 1),
            ["starts-with"] = new(XPathFunction.StartsWith, XPathResultKind.Boolean, 2, 2),
            ["string"] = new(XPathFunction.String, XPathResultKind.Text, 0, 1),
            ["string-length"] = new(XPathFunction.StringLength, XPathResultKind.Number, 0, 1),
            ["substring"] = new(XPathFunction.Substring, XPathResultKind.Text, 2, 3),
            ["substring-after"] = new(XPathFunction.SubstringAfter, XPathResultKind.Text, 2, 2),
            ["substring-before"] = new(XPathFunction.SubstringBefore, XPathResultKind.Text, 2, 2),
            ["sum"] = new(XPathFunction.Sum, XPathResultKind.Number, 1, 1),
            ["translate"] = new(XPathFunction.Translate, XPathResultKind.Text, 3, 3),
            ["true"] = new(XPathFunction.True, XPathResultKind.Boolean, 0, 0),
        };
        return definitions.ToFrozenDictionary(StringComparer.Ordinal);
    }
}
