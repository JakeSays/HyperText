using Std.Html.Dom;
using Std.Html.Editing.Content;

namespace Std.Html.Editing.Formats;

// A look of characters that a command can change, such as bold. A value is a text, and null means that the format is off.
internal abstract class CharacterFormat
{
    // Whether the elements that set this format can also be blocks. Their content cannot switch it off on its own.
    public virtual bool IncludesBlocks => false;

    // Whether images and the like can have the format as well.
    public virtual bool IncludesSymbols => false;

    // The value of a text or a symbol
    public string? FindValue(ContentTree tree, Node leaf)
    {
        return FindValueIn(tree, leaf.ParentElement ?? tree.Root);
    }

    // The value that a text directly inside of the element has
    public abstract string? FindValueIn(ContentTree tree, Element container);

    // The same value in the form that the search returns
    public virtual string? Normalize(string? value)
    {
        return value;
    }

    // Whether the element sets a value for its content.
    public abstract bool IsSetBy(ContentTree tree, Element element);

    // Whether the element does not have any other purpose than this format, such as "b".
    public abstract bool IsPurpose(Element element);

    // Removes the format from the attributes of an element, as far as this is possible.
    public abstract void RemoveFrom(ContentTree tree, Element element);

    // Creates an element whose content has the value. The result is null if this is not possible.
    public abstract Element? CreateWrapper(Document document, string? value);

    // Changes a wrapper that does not have the value at its place in the message. Most wrappers do not need this.
    public virtual void Complete(ContentTree tree, Element wrapper, string? value)
    {
    }

    // Whether an element can be inside of the wrapper and does not influence the result.
    public virtual bool CanBeInside(ContentTree tree, Element element)
    {
        return !IsSetBy(tree, element);
    }
}
