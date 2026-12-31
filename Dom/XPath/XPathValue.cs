using System;
using System.Collections.Generic;

namespace HyperText.Dom.XPath;

// The value of an expression or of a part of it.
internal readonly struct XPathValue
{
    // Also 1 or 0 for a truth value.
    private readonly double _number;
    private readonly string? _text;
    private readonly List<Node>? _nodes;

    public XPathResultKind Kind { get; }

    // In document order, with each node once. Each value has a list of its own, which the receiver
    // can change.
    public List<Node> Nodes => _nodes ?? throw new InvalidOperationException("The value is not a list of nodes.");

    public XPathValue(bool value)
    {
        Kind = XPathResultKind.Boolean;
        _number = value
            ? 1
            : 0;
    }

    public XPathValue(double value)
    {
        Kind = XPathResultKind.Number;
        _number = value;
    }

    public XPathValue(string value)
    {
        Kind = XPathResultKind.Text;
        _text = value;
    }

    public XPathValue(List<Node> value)
    {
        Kind = XPathResultKind.Nodes;
        _nodes = value;
    }

    public bool ConvertToBoolean()
    {
        switch (Kind)
        {
            case XPathResultKind.Boolean:
            case XPathResultKind.Number:
                return _number != 0 && !double.IsNaN(_number);
            case XPathResultKind.Text:
                return _text is not "";
            case XPathResultKind.Nodes:
                return Nodes.Count > 0;
            default:
                throw new InvalidOperationException("The kind of the value is unknown.");
        }
    }

    public double ConvertToNumber()
    {
        switch (Kind)
        {
            case XPathResultKind.Boolean:
            case XPathResultKind.Number:
                return _number;
            case XPathResultKind.Text:
            case XPathResultKind.Nodes:
                return XPathNumbers.Parse(ConvertToText());
            default:
                throw new InvalidOperationException("The kind of the value is unknown.");
        }
    }

    public string ConvertToText()
    {
        switch (Kind)
        {
            case XPathResultKind.Boolean:
                return _number == 0
                    ? "false"
                    : "true";
            case XPathResultKind.Number:
                return XPathNumbers.Format(_number);
            case XPathResultKind.Text:
                return _text!;
            case XPathResultKind.Nodes:
                return Nodes is [var first, ..]
                    ? GetText(first)
                    : "";
            default:
                throw new InvalidOperationException("The kind of the value is unknown.");
        }
    }

    // The standard calls this the string-value of a node.
    public static string GetText(Node node)
    {
        return node is Document document
            ? document.DocumentElement?.TextContent ?? ""
            : node.TextContent ?? "";
    }
}
