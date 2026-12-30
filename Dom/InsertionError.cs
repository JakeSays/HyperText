namespace HyperText.Dom;

// Why a node cannot be inserted at some place.
internal enum InsertionError
{
    // The node is a document or an attribute.
    NotInsertable,

    // The new parent is inside of the node.
    ContainsParent,

    // The node that marks the place has another parent.
    ReferenceIsNotAChild,

    TextInDocument,

    DoctypeOutsideDocument,

    SecondRootElement,

    SecondDoctype,

    ElementBeforeDoctype,

    DoctypeAfterElement,

    // Moving with the state is only possible inside of one tree.
    OtherTree,

    // Only elements, text and comments can move with their state.
    NotMovable,
}
