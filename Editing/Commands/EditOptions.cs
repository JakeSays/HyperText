using System.Collections.Generic;
using Std.Html.Editing.Formats;
using Std.Html.Editing.Typing;
using Std.Html.Parsing;

namespace Std.Html.Editing.Commands;

// The settings of the host that commands depend on
internal sealed class EditOptions
{
    public const int DefaultMaximumQuoteLevel = 50;

    private static readonly int DefaultMaximumTreeDepth = new HtmlParserOptions().MaximumTreeDepth;

    public EnterInQuote EnterInQuote { get; set; }

    // If this is false, the message only consists of lines of text and of quotes.
    public bool AllowFormatting { get; set; } = true;

    // What changes on its own while the user types
    public AutomaticFormats AutomaticFormats { get; set; } = AutomaticFormats.All;

    // Each sign for a quote at the start of a plain line becomes an element, and the layout cannot handle any number of them. The other
    // signs remain a part of the text.
    public int MaximumQuoteLevel { get; set; } = DefaultMaximumQuoteLevel;

    // How many elements can be inside of each other. This is the limit of the parser, so that a saved draft has the same structure later.
    public int MaximumTreeDepth { get; set; } = DefaultMaximumTreeDepth;

    // The font, its size and its color for new lines. If they are missing, the settings of the reader apply.
    public Dictionary<InheritedFormat, string> DefaultFormats { get; } = [];
}
