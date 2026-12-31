using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;

namespace HyperText.Dom.XPath;

// A function with its arguments. The parser has checked their number and kinds.
internal sealed class XPathFunctionCall : XPathTerm
{
    private readonly XPathFunction _function;
    private readonly ImmutableArray<XPathTerm> _arguments;

    public override XPathResultKind Kind { get; }

    public override bool DependsOnPosition { get; }

    public XPathFunctionCall(XPathFunctionDefinition definition, ImmutableArray<XPathTerm> arguments)
    {
        _function = definition.Function;
        _arguments = arguments;
        Kind = definition.Kind;
        DependsOnPosition = _function is XPathFunction.Position or XPathFunction.Last || arguments.Any(argument => argument.DependsOnPosition);
    }

    public override XPathValue Evaluate(in XPathContext context)
    {
        switch (Kind)
        {
            case XPathResultKind.Boolean:
                return new XPathValue(EvaluateBoolean(context));
            case XPathResultKind.Number:
                return new XPathValue(EvaluateNumber(context));
            case XPathResultKind.Text:
                return new XPathValue(EvaluateText(context));
            case XPathResultKind.Nodes:
                // This is the only function for nodes.
                return new XPathValue(FindElementsById(context));
            default:
                throw new InvalidOperationException("The kind of the function is unknown.");
        }
    }

    // A function of another kind goes through Evaluate, which converts its value. This is also true
    // for the next two methods.
    public override bool EvaluateBoolean(in XPathContext context)
    {
        if (Kind is not XPathResultKind.Boolean)
        {
            return base.EvaluateBoolean(context);
        }

        return _function switch
        {
            XPathFunction.Boolean => _arguments[0].EvaluateBoolean(context),
            XPathFunction.Contains => _arguments[0].EvaluateText(context).Contains(_arguments[1].EvaluateText(context), StringComparison.Ordinal),
            XPathFunction.False => false,
            XPathFunction.Lang => HasLanguage(context),
            XPathFunction.Not => !_arguments[0].EvaluateBoolean(context),
            XPathFunction.StartsWith => _arguments[0].EvaluateText(context).StartsWith(_arguments[1].EvaluateText(context), StringComparison.Ordinal),
            XPathFunction.True => true,
            _ => throw CreateFunctionException(),
        };
    }

    public override double EvaluateNumber(in XPathContext context)
    {
        if (Kind is not XPathResultKind.Number)
        {
            return base.EvaluateNumber(context);
        }

        return _function switch
        {
            XPathFunction.Ceiling => Math.Ceiling(_arguments[0].EvaluateNumber(context)),
            XPathFunction.Count => _arguments[0].Evaluate(context).Nodes.Count,
            XPathFunction.Floor => Math.Floor(_arguments[0].EvaluateNumber(context)),
            XPathFunction.Last => context.Size,
            XPathFunction.Number => _arguments[0].EvaluateNumber(context),
            XPathFunction.Position => context.Position,
            XPathFunction.Round => XPathNumbers.Round(_arguments[0].EvaluateNumber(context)),
            XPathFunction.StringLength => XPathText.CountCharacters(_arguments[0].EvaluateText(context)),
            XPathFunction.Sum => CalculateSum(context),
            _ => throw CreateFunctionException(),
        };
    }

    public override string EvaluateText(in XPathContext context)
    {
        if (Kind is not XPathResultKind.Text)
        {
            return base.EvaluateText(context);
        }

        return _function switch
        {
            XPathFunction.Concat => Concatenate(context),
            XPathFunction.LocalName => GetLocalName(FindFirstNode(context)),
            XPathFunction.Name => GetName(FindFirstNode(context)),
            XPathFunction.NamespaceUri => GetNamespaceUri(FindFirstNode(context)),
            XPathFunction.NormalizeSpace => XPathText.NormalizeSpace(_arguments[0].EvaluateText(context)),
            XPathFunction.String => _arguments[0].EvaluateText(context),
            XPathFunction.Substring => GetSubstring(context),
            XPathFunction.SubstringAfter => XPathText.GetPartAfter(_arguments[0].EvaluateText(context), _arguments[1].EvaluateText(context)),
            XPathFunction.SubstringBefore => XPathText.GetPartBefore(_arguments[0].EvaluateText(context), _arguments[1].EvaluateText(context)),
            XPathFunction.Translate => XPathText.Translate(_arguments[0].EvaluateText(context), _arguments[1].EvaluateText(context), _arguments[2].EvaluateText(context)),
            _ => throw CreateFunctionException(),
        };
    }

    private InvalidOperationException CreateFunctionException()
    {
        return new InvalidOperationException($"The function '{_function}' does not have a value of the kind '{Kind}'.");
    }

    private string Concatenate(in XPathContext context)
    {
        var text = new StringBuilder();
        foreach (var argument in _arguments)
        {
            text.Append(argument.EvaluateText(context));
        }

        return text.ToString();
    }

    private string GetSubstring(in XPathContext context)
    {
        var length = _arguments.Length > 2
            ? _arguments[2].EvaluateNumber(context)
            : double.PositiveInfinity;
        return XPathText.GetSubstring(_arguments[0].EvaluateText(context), _arguments[1].EvaluateNumber(context), length);
    }

    private double CalculateSum(in XPathContext context)
    {
        var sum = 0.0;
        foreach (var node in _arguments[0].Evaluate(context).Nodes)
        {
            sum += XPathNumbers.Parse(XPathValue.GetText(node));
        }

        return sum;
    }

    private Node? FindFirstNode(in XPathContext context)
    {
        return _arguments[0].Evaluate(context).Nodes is [var first, ..]
            ? first
            : null;
    }

    private static string GetLocalName(Node? node)
    {
        return node switch
        {
            Element element => element.Name.LocalName,
            AttributeNode attribute => attribute.Name.LocalName,
            ProcessingInstruction instruction => instruction.Target,
            _ => "",
        };
    }

    private static string GetName(Node? node)
    {
        return node switch
        {
            Element element => element.Name.QualifiedName,
            AttributeNode attribute => attribute.Name.QualifiedName,
            ProcessingInstruction instruction => instruction.Target,
            _ => "",
        };
    }

    private static string GetNamespaceUri(Node? node)
    {
        return node switch
        {
            Element element => element.Name.NamespaceUri ?? "",
            AttributeNode attribute => attribute.Name.NamespaceUri ?? "",
            _ => "",
        };
    }

    // The language of the closest element with the attribute xml:lang. "en" includes "en-US", for
    // example.
    private bool HasLanguage(in XPathContext context)
    {
        var language = _arguments[0].EvaluateText(context);
        var node = (context.Node as AttributeNode)?.OwnerElement ?? context.Node;
        while (node is not null)
        {
            if (node is Element element && element.GetAttributeWithNamespace(NamespaceUris.Xml, "lang") is { } actualLanguage)
            {
                var hasSuffix = actualLanguage.Length > language.Length && actualLanguage[language.Length] is '-';
                var comparedLanguage = hasSuffix
                    ? actualLanguage[..language.Length]
                    : actualLanguage;
                return AsciiLetters.AreEqualIgnoringCase(comparedLanguage, language);
            }

            node = node.Parent;
        }

        return false;
    }

    // The argument contains ids with white space between them. For nodes, this is the text of all
    // of them.
    private List<Node> FindElementsById(in XPathContext context)
    {
        var value = _arguments[0].Evaluate(context);
        var ids = value.Kind is XPathResultKind.Nodes
            ? string.Join(' ', value.Nodes.ConvertAll(XPathValue.GetText))
            : value.ConvertToText();
        var root = XPathNodeOrder.GetRoot(context.Node);
        var elements = new HashSet<Node>();
        foreach (var id in ids.Split([' ', '\t', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries))
        {
            if (FindElementById(root, id) is { } element)
            {
                elements.Add(element);
            }
        }

        var result = new List<Node>(elements);
        XPathNodeOrder.Sort(result);
        return result;
    }

    private static Element? FindElementById(Node root, string id)
    {
        return root switch
        {
            Document document => document.FindElementById(id),
            DocumentFragment fragment => fragment.FindElementById(id),
            Element element when element.Id == id => element,
            Element element => element.FindDescendantById(id),
            _ => null,
        };
    }
}
