namespace HyperText.Css.Selectors;

// How the element of a compound selector relates to the one of the compound on its left.
internal enum CssCombinator : byte
{
    // For the leftmost compound.
    None,

    // " "
    Descendant,

    // ">"
    Child,

    // "+"
    NextSibling,

    // "~"
    SubsequentSibling,

    // The next kinds do not have a character of their own. A pseudo-element implies them, because
    // it stands for another element than the rest of its compound.

    // From a host to an element of its shadow tree with a certain "part" attribute.
    Part,

    // From a slot to an element that is assigned to it.
    SlottedElement,

    // From an element to one that the browser itself put inside, such as the placeholder of a text
    // field.
    InnerElement,
}
