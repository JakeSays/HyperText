using HyperText.Css;
using HyperText.Css.Selectors;
using HyperText.Dom;

namespace HyperText.Style.Selectors;

// Selectors that a caller passes as a text. Their result does not depend on the mouse, because only
// the viewer knows about it.
internal sealed class SelectorQuery
{
    private readonly CssSelectorList _selectors;
    private readonly SelectorMatcher _matcher;
    private readonly SelectorContext _context;

    // If the node is an element, ":scope" stands for it.
    public SelectorQuery(string selectors, ContainerNode node)
    {
        var document = node.Document;
        var parserContext = new CssParserContext(
            document.Format is DocumentFormat.Html,
            document.Mode is DocumentMode.Quirks,
            CssParserOptions.Default);
        _selectors = CssSelectorParser.Parse(selectors, parserContext, new CssNamespaces())
            ?? throw new DomException(DomErrorKind.Syntax, $"The selector '{selectors}' is not valid.");
        _matcher = new SelectorMatcher(document, new ElementStates());
        _context = new SelectorContext(node.GetRoot() as ContainerNode, node as Element);
    }

    public bool Matches(Element element)
    {
        return _matcher.Matches(_selectors, element, _context);
    }
}
