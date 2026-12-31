using System.Collections.Generic;
using HyperText.Css.Rules;
using HyperText.Css.Syntax;

namespace HyperText.Css.ObjectModel;

// The place of declarations in the current text: the block of a rule, or a "style" attribute
internal abstract class BlockPlace
{
    // Decides which declarations are possible.
    public abstract CssRuleKind Kind { get; }

    public abstract CssParserContext Context { get; }

    public abstract string Text { get; }

    // The part of the text for declarations. It ends before the first rule in the block.
    public abstract CssSourceRange Range { get; }

    // Whether the end of the range is also the end of the block.
    public abstract bool IsWholeBlock { get; }

    // The space between two declarations if the text does not show which one its author prefers
    public abstract string UsualSpace { get; }

    // The declarations directly in the block, in the order of the text
    public abstract List<CssDeclarationSource> FindDeclarations();

    // The content of an empty block that gets its first declaration
    public abstract string CreateContent(string declaration);

    // Changes the text. The result is false if the block does not belong to a style sheet anymore,
    // or if the change would affect other rules.
    public abstract bool Change(TextEdits edits, bool isEmpty);
}
