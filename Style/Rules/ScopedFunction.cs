using HyperText.Css.Rules;
using HyperText.Dom;

namespace HyperText.Style.Rules;

// A function from an "@function" rule, and the tree of its style sheet. The names in the body of
// the function relate to this tree.
internal sealed class ScopedFunction
{
    public CssFunctionRule Rule { get; }

    // The document or a shadow root, or null for a style sheet of the host
    public ContainerNode? Tree { get; }

    public ScopedFunction(CssFunctionRule rule, ContainerNode? tree)
    {
        Rule = rule;
        Tree = tree;
    }
}
