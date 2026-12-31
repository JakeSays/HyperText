using HyperText.Layout.Styles;

namespace HyperText.Layout.Boxes;

// The place where the tree builder currently adds boxes. An element with "display: contents" shares
// it with its parent.
internal sealed class AttachContext
{
    // The box around combined characters if it is the last part of the container, or null
    private LayoutBlock? _combinedText;

    public LayoutContainer Container { get; }

    // The last text or box that is not floating or absolute. Spaces after it can disappear.
    public LayoutNode? Previous { get; private set; }

    public AttachContext(LayoutContainer container)
    {
        Container = container;
    }

    // The text is that in an anonymous element for the style of "display: contents". The spaces
    // after it only depend on the text.
    public void Add(LayoutNode node, LayoutText? innerText = null)
    {
        if (Container is LayoutFormula formula && !formula.Accepts(node))
        {
            // The text is not displayed, so the spaces beside it do not matter either.
            return;
        }

        if (node is LayoutText text && text.Style.CombinesCharacters && !Container.Style.Direction.IsHorizontal)
        {
            AddCombinedText(text);
            return;
        }

        _combinedText = null;
        Container.Add(node);
        if (!node.IsFloatingOrAbsolute)
        {
            Previous = innerText ?? node;
        }
    }

    // Neighboring texts share the same box.
    private void AddCombinedText(LayoutText text)
    {
        var tree = text.Tree;
        if (_combinedText is null)
        {
            var style = tree.Styles.CreateCombinedText(text.Style, tree.Fonts.GetMetrics(text.Style));
            _combinedText = new LayoutBlock(tree, null, style) { IsCombinedText = true };
            Container.Add(_combinedText);
            Previous = _combinedText;
        }

        _combinedText.Add(new LayoutText(tree, text.Source, _combinedText.Style, text.Text, text.Kind, text.PseudoElement));
    }
}
