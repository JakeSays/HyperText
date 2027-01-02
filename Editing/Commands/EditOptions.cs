using System;
using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Editing.Formats;
using HyperText.Editing.Typing;
using HyperText.Parsing;

namespace HyperText.Editing.Commands;

// The settings of the host that commands depend on
internal sealed class EditOptions
{
    public const int DefaultMaximumQuoteLevel = 50;

    private static readonly int DefaultMaximumTreeDepth = new HtmlParserOptions().MaximumTreeDepth;

    // Whether the Enter key splits a quote at once, for a comment. Otherwise, only a second one on
    // the new empty line does.
    public bool SplitQuotes { get; set; }

    // Whether new quotes have the mark and the look of those in email. Otherwise, they are plain
    // "blockquote" elements.
    public bool UseCiteQuotes { get; set; }

    // Whether misspelled words in quotes are marked. In a reply, quotes contain the text of
    // somebody else.
    public bool CheckQuotes { get; set; } = true;

    // If this is false, the document only consists of lines of text and of quotes.
    public bool AllowFormatting { get; set; } = true;

    // What changes on its own while the user types
    public AutomaticFormats AutomaticFormats { get; set; } = AutomaticFormats.All;

    // Each sign for a quote at the start of a plain line becomes an element, and the layout cannot
    // handle any number of them. The other signs remain a part of the text.
    public int MaximumQuoteLevel { get; set; } = DefaultMaximumQuoteLevel;

    // How many elements can be inside each other. This is the limit of the parser, so that a
    // saved draft has the same structure later.
    public int MaximumTreeDepth { get; set; } = DefaultMaximumTreeDepth;

    // The element for a new line outside lists and the like, either "div" or "p"
    public HtmlTag LineTag { get; set; } = HtmlTag.Div;

    // Finds elements that the user can only change as a whole, in addition to pictures and the
    // like. The value is null if there are none.
    public Predicate<Element>? IsObject { get; set; }

    // The font, its size and its color for new lines. If they are missing, the settings of the
    // reader apply.
    public Dictionary<InheritedFormat, string> DefaultFormats { get; } = [];
}
