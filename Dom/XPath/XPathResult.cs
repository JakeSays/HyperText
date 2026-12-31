using System.Collections.Immutable;

namespace HyperText.Dom.XPath;

/// <summary>The result of <see cref="XPathExpression.Evaluate" />.</summary>
public sealed class XPathResult
{
    private readonly XPathValue _value;

    /// <summary>What the result is, before any conversion.</summary>
    public XPathResultKind Kind => _value.Kind;

    /// <summary>
    /// The nodes in document order, each of them once. For another kind of result, the list is
    /// empty.
    /// </summary>
    public ImmutableArray<Node> Nodes { get; }

    internal XPathResult(XPathValue value)
    {
        _value = value;
        Nodes = value.Kind is XPathResultKind.Nodes
            ? [.. value.Nodes]
            : [];
    }

    /// <summary>Converts the result by the rules of the function <c>boolean</c>.</summary>
    /// <returns>
    /// True for a list with nodes, for text that is not empty, and for a number except for 0 and
    /// NaN.
    /// </returns>
    public bool ConvertToBoolean()
    {
        return _value.ConvertToBoolean();
    }

    /// <summary>Converts the result by the rules of the function <c>number</c>.</summary>
    /// <returns>
    /// The number. This is NaN if the text of the first node, or the text itself, is something
    /// else.
    /// </returns>
    public double ConvertToNumber()
    {
        return _value.ConvertToNumber();
    }

    /// <summary>Converts the result by the rules of the function <c>string</c>.</summary>
    /// <returns>
    /// The text. For a list of nodes, this is the text of the first one, or empty.
    /// </returns>
    public string ConvertToText()
    {
        return _value.ConvertToText();
    }
}
