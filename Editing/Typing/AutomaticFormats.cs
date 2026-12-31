using System;

namespace HyperText.Editing.Typing;

/// <summary>
/// What the editor changes on its own while the user types. Each of these changes is a step of its
/// own in the history, so undoing it brings back exactly what the user has typed.
/// </summary>
[Flags]
public enum AutomaticFormats
{
    /// <summary>The text stays as the user types it.</summary>
    None = 0,

    /// <summary>
    /// A star or a hyphen and a space at the start of a paragraph turn it into a list with bullets.
    /// </summary>
    BulletedLists = 1,

    /// <summary>
    /// The text <c>1.</c> and a space at the start of a paragraph turn it into a list with numbers.
    /// </summary>
    NumberedLists = 2,

    /// <summary>
    /// Three hyphens in a paragraph of their own become a horizontal line when the user presses
    /// Enter.
    /// </summary>
    HorizontalLines = 4,

    /// <summary>Two hyphens become a dash.</summary>
    Dashes = 8,

    /// <summary>
    /// A fraction such as <c>1/2</c> becomes a single character. This also applies to 1/4 and 3/4.
    /// </summary>
    Fractions = 16,

    /// <summary>
    /// The letters of an ordinal number such as <c>1st</c> become small and move up.
    /// </summary>
    Ordinals = 32,

    /// <summary>
    /// The address of a web page or of a person becomes a link. This happens after a space, after
    /// Enter, and when the control loses the focus.
    /// </summary>
    Links = 64,

    /// <summary>All of these changes.</summary>
    All = BulletedLists | NumberedLists | HorizontalLines | Dashes | Fractions | Ordinals | Links,
}
