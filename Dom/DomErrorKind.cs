namespace HyperText.Dom;

/// <summary>
/// The kinds of errors that the DOM Standard defines. Browsers call the first one
/// "HierarchyRequestError".
/// </summary>
public enum DomErrorKind
{
    /// <summary>The tree would break a rule, for example with a node inside itself.</summary>
    HierarchyRequest,

    /// <summary>The object belongs to another document or tree.</summary>
    WrongDocument,

    /// <summary>A name or text contains a character that is not allowed there.</summary>
    InvalidCharacter,

    /// <summary>The object is not where the caller expects it.</summary>
    NotFound,

    /// <summary>The operation does not exist for this kind of object.</summary>
    NotSupported,

    /// <summary>
    /// The object must not change, such as a document that an element is replaced in with markup.
    /// </summary>
    NoModificationAllowed,

    /// <summary>The attribute already belongs to another element.</summary>
    AttributeInUse,

    /// <summary>The object is in a state that does not allow the operation.</summary>
    InvalidState,

    /// <summary>A text does not follow the syntax that it should have.</summary>
    Syntax,

    /// <summary>The object cannot be changed in this way.</summary>
    InvalidModification,

    /// <summary>A name does not fit its namespace.</summary>
    Namespace,

    /// <summary>The operation is not possible for a node of this kind.</summary>
    InvalidNodeType,

    /// <summary>An offset is outside of the node.</summary>
    IndexSize,

    /// <summary>The operation was canceled.</summary>
    Abort,

    /// <summary>The operation was too slow.</summary>
    Timeout,

    /// <summary>The operation needs a permission or an action of the user.</summary>
    NotAllowed,
}
