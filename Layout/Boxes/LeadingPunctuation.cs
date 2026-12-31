namespace HyperText.Layout.Boxes;

// How far the search for the first letter of a block is. Punctuation marks before the letter belong
// to it, and can be in other elements.
internal enum LeadingPunctuation
{
    NotStarted,

    // Only punctuation marks so far
    Started,

    // The letter is the next character, or there is something else in its place.
    Finished,
}
