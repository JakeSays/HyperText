using System;
using HyperText.Dom;

namespace HyperText.Ui.Common.Html;

/// <summary>
/// Describes a link that the user activated. The control itself never opens a URI.
/// </summary>
public sealed class LinkEventArgs : EventArgs
{
    /// <summary>The element of the link.</summary>
    public Element Link { get; }

    /// <summary>The absolute URI, or the text of the attribute if it is not a valid URI.</summary>
    public string Uri { get; }

    /// <summary>
    /// The visible text of the link. A message can deceive the reader with a text that looks like
    /// another URI.
    /// </summary>
    public string Text { get; }

    internal LinkEventArgs(Element link, string uri, string text)
    {
        Link = link;
        Uri = uri;
        Text = text;
    }
}
