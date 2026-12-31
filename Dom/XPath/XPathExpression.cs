using System;
using System.Collections.Immutable;

namespace HyperText.Dom.XPath;

/// <summary>
/// An expression of XPath 1.0, such as <c>//table[@class='data']/tbody/tr[1]</c>.
/// </summary>
/// <remarks>
/// <para>
/// In an HTML document, a simple name such as <c>table</c> stands for an element of HTML, and
/// uppercase and lowercase letters are the same. In an XML document, such a name stands for an
/// element outside of every namespace.
/// </para>
/// <para>
/// As in browsers, the axis <c>namespace</c> is always empty. Variables are not possible, because
/// the DOM Standard does not have any way to define them.
/// </para>
/// <para>
/// An instance can be used for any number of documents, and by several threads at the same time.
/// </para>
/// </remarks>
public sealed class XPathExpression
{
    private const int DefaultMaximumDepth = 200;

    private readonly XPathTerm _term;

    /// <summary>The text of the expression.</summary>
    public string Text { get; }

    /// <summary>The kind of every result of this expression.</summary>
    public XPathResultKind Kind => _term.Kind;

    private XPathExpression(string text, XPathTerm term)
    {
        Text = text;
        _term = term;
    }

    /// <summary>Checks and prepares an expression.</summary>
    /// <param name="text">The expression.</param>
    /// <param name="findNamespace">
    /// Returns the URI of the namespace for a prefix, or null for an unknown one.
    /// <see cref="Node.LookupNamespace" /> of a node fits here. If this method is null, only the
    /// prefix <c>xml</c> is possible.
    /// </param>
    /// <param name="maximumDepth">
    /// How many parentheses, conditions and function calls can be inside of each other. Each level
    /// needs space on the stack, so a very large value makes it possible to end the process with an
    /// expression from a source that is not trusted.
    /// </param>
    /// <returns>The expression.</returns>
    /// <exception cref="DomException">
    /// The expression is not valid, has an unknown prefix, or is nested too deeply.
    /// </exception>
    public static XPathExpression Parse(string text, Func<string, string?>? findNamespace = null, int maximumDepth = DefaultMaximumDepth)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maximumDepth, 1);
        return new XPathExpression(text, XPathParser.Parse(text, findNamespace, maximumDepth));
    }

    /// <summary>Evaluates the expression.</summary>
    /// <param name="contextNode">
    /// The node where a relative path starts. For an absolute path, this is any node of the tree,
    /// which can also be a shadow tree or a fragment.
    /// </param>
    /// <returns>The result, which does not follow later changes of the tree.</returns>
    /// <exception cref="DomException">The context node is a doctype.</exception>
    public XPathResult Evaluate(Node contextNode)
    {
        return new XPathResult(_term.Evaluate(CreateContext(contextNode)));
    }

    /// <summary>Finds all nodes that the expression stands for.</summary>
    /// <param name="contextNode">The node where a relative path starts.</param>
    /// <returns>The nodes in document order, each of them once.</returns>
    /// <exception cref="DomException">
    /// The context node is a doctype, or the expression stands for something else than nodes.
    /// </exception>
    public ImmutableArray<Node> FindNodes(Node contextNode)
    {
        RequireNodes();
        return [.. _term.Evaluate(CreateContext(contextNode)).Nodes];
    }

    /// <summary>Finds the first node that the expression stands for.</summary>
    /// <param name="contextNode">The node where a relative path starts.</param>
    /// <returns>The first node in document order, or null.</returns>
    /// <exception cref="DomException">
    /// The context node is a doctype, or the expression stands for something else than nodes.
    /// </exception>
    public Node? FindFirstNode(Node contextNode)
    {
        RequireNodes();
        return _term.Evaluate(CreateContext(contextNode)).Nodes is [var first, ..]
            ? first
            : null;
    }

    /// <summary>Returns the text of the expression.</summary>
    /// <returns>The value of <see cref="Text" />.</returns>
    public override string ToString()
    {
        return Text;
    }

    // The outermost expression is evaluated for a list with a single node.
    private static XPathContext CreateContext(Node contextNode)
    {
        return contextNode is DocumentType
            ? throw new DomException(DomErrorKind.NotSupported, "A doctype cannot be the context node of an expression.")
            : new XPathContext(contextNode, 1, 1);
    }

    private void RequireNodes()
    {
        if (Kind is not XPathResultKind.Nodes)
        {
            throw new DomException(DomErrorKind.InvalidState, $"The expression '{Text}' does not stand for nodes.");
        }
    }
}
