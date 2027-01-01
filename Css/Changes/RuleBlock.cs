using System.Collections.Generic;
using HyperText.Css.ObjectModel;
using HyperText.Css.Rules;
using HyperText.Css.Syntax;

namespace HyperText.Css.Changes;

// The declarations in the block of a rule
internal sealed class RuleBlock : BlockPlace
{
    private readonly StyleSheetRule _rule;

    public override CssRuleKind Kind { get; }

    public override CssStyleSheetParser Parser => _rule.Current.Source.Parser;

    public override string Text => _rule.Current.Source.Text;

    public override CssSourceRange Range
    {
        get
        {
            var block = GetBlock();
            var children = RuleStructure.FindChildren(_rule.Current.Node);
            return children.Length == 0
                ? block
                : new CssSourceRange(block.Start, children[0].Range.Start);
        }
    }

    public override bool IsWholeBlock
    {
        get
        {
            var node = _rule.Current.Node;
            return !RuleStructure.IsDeclarations(node) && RuleStructure.FindChildren(node).Length == 0;
        }
    }

    public override string UsualSpace => "";

    public RuleBlock(StyleSheetRule rule, CssRuleKind kind)
    {
        _rule = rule;
        Kind = kind;
    }

    public override List<CssDeclarationSource> FindDeclarations()
    {
        var rule = _rule.Current;
        return rule.Source.FindDeclarations(rule.Node);
    }

    public override string CreateContent(string declaration)
    {
        return BlankBlock.CreateInsertion(Text, GetBlock()).CreateText(declaration);
    }

    public override bool Change(TextEdits edits, bool isEmpty)
    {
        return _rule.ChangeDeclarations(edits, isEmpty);
    }

    private CssSourceRange GetBlock()
    {
        return RuleLayout.Create(Text, _rule.Current.Node).Block!.Value;
    }
}
