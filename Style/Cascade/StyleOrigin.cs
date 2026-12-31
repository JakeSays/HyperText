namespace HyperText.Style.Cascade;

// Where a style comes from. A later one wins, but the order is the opposite one for declarations
// with "!important".
internal enum StyleOrigin : byte
{
    // The style sheet that every document has.
    BuiltIn,

    // The style sheets of the application that shows the document.
    User,

    // Attributes such as "bgcolor" and "width".
    LegacyAttribute,

    // The style sheets and the "style" attributes of the document.
    Author,
}
