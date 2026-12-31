using HyperText.Css.Selectors;
using HyperText.Dom;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Boxes;

// The pseudo-element "::first-letter"
internal sealed partial class LayoutTreeBuilder
{
    // Puts the first letter of a block into an element of its own, after all other content of the
    // block is complete. The text with the letter is cut into two objects.
    private void AddFirstLetter(Element element, ElementStyle elementStyle, LayoutBlock block)
    {
        var owner = block.PseudoElement;
        if (elementStyle.FindPseudoElement(CssPseudoElement.FirstLetter, owner) is not { } style
            || FirstLetterFinder.Find(block, out var length) is not { } text)
        {
            return;
        }

        // The letter inherits from the element around the text and from "::first-line".
        var container = text.Parent!;
        var containerStyle = FirstLineStyles.GetStyle(container);
        if (containerStyle != elementStyle.Style)
        {
            style = _tree.Engine.FindPartStyle(element, CssPseudoElement.FirstLetter, containerStyle, owner)!;
        }

        var textStyle = style;
        LayoutContainer letter;
        if (InitialLetter.Find(style) is { } initialLetter)
        {
            // As in Chrome, the style of "::first-line" does not have an influence on the size in
            // an inline block.
            var paragraph = FindBlock(container);
            var paragraphStyle = paragraph.Style.Box.Display.IsInline
                ? paragraph.Style
                : FirstLineStyles.GetStyle(paragraph);
            style = _tree.Styles.CreateInitialLetterBox(style);
            textStyle = _tree.Styles.CreateInitialLetterText(style, initialLetter, paragraphStyle, _tree.Fonts);
            letter = new LayoutBlock(_tree, element, style, LayoutBoxKind.Block, CssPseudoElement.FirstLetter) { IsInitialLetter = true };
        }
        else
        {
            letter = (LayoutContainer)CreateNode(element, style, CssPseudoElement.FirstLetter);
        }

        letter.Parent = container;
        letter.Add(new LayoutText(_tree, text.Source, textStyle, text.Text[..length], LayoutTextKind.Text, text.PseudoElement));
        var rest = text.FindRest(length);
        rest.Parent = container;
        var index = container.Children.IndexOf(text);
        container.Children[index] = rest;
        container.Children.Insert(index, letter);
        block.HasFirstLetter = true;

        // The elements around the letter depend on everything before them, so they must not be a
        // part of the next tree.
        for (var node = container; node is not null && node != block; node = node.Parent)
        {
            if (node is { PseudoElement: null, Source.RenderingData: ElementStyle { LayoutData: { } data } })
            {
                data.IsOutdated = true;
            }
        }
    }

    private static LayoutBlock FindBlock(LayoutContainer container)
    {
        while (container is not LayoutBlock)
        {
            container = container.Parent!;
        }

        return (LayoutBlock)container;
    }
}
