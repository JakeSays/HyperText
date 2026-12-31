using System.Collections.Generic;
using HyperText.Css.Rules;
using HyperText.Css.Syntax;
using HyperText.Dom;

namespace HyperText.Css.ObjectModel;

// The declarations of a "style" attribute. The attribute always contains the current text, so there
// is nothing to update.
internal sealed class AttributeBlock : BlockPlace
{
    private readonly Element _element;

    public override CssRuleKind Kind => CssRuleKind.Style;

    public override CssParserContext Context { get; }

    public override string Text => CssUnfinishedText.Complete(_element.GetAttribute(HtmlAttribute.Style) ?? "", true);

    public override CssSourceRange Range => new(0, Text.Length);

    public override bool IsWholeBlock => true;

    public override string UsualSpace => " ";

    public AttributeBlock(Element element, CssParserContext context)
    {
        _element = element;
        Context = context;
    }

    public override List<CssDeclarationSource> FindDeclarations()
    {
        var declarations = new List<CssDeclarationSource>();
        new CssRuleParser(Text, Context, declarations).ReadDeclarations(Kind);
        return declarations;
    }

    public override string CreateContent(string declaration)
    {
        return declaration;
    }

    public override bool Change(TextEdits edits, bool isEmpty)
    {
        var oldText = Text;
        var text = edits.Apply(oldText, new CssSourceRange(0, oldText.Length));
        if (TextScanner.IsBlank(text, new CssSourceRange(0, text.Length)))
        {
            _element.RemoveAttribute(HtmlAttribute.Style);
        }
        else if (text != oldText)
        {
            _element.SetAttribute(HtmlAttribute.Style, text);
        }

        return true;
    }
}
