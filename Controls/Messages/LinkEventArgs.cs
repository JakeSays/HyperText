using System;
using Std.Html.Dom;

namespace Std.Html.Controls.Messages;

/// <summary>Describes a link that the user activated. The control itself never opens an address.</summary>
public sealed class LinkEventArgs : EventArgs
{
    /// <summary>The element of the link.</summary>
    public Element Link { get; }

    /// <summary>The absolute address, or the text of the attribute if it is not a valid address.</summary>
    public string Address { get; }

    /// <summary>
    /// The visible text of the link. A message can deceive the reader with a text that looks like another address.
    /// </summary>
    public string Text { get; }

    internal LinkEventArgs(Element link, string address, string text)
    {
        Link = link;
        Address = address;
        Text = text;
    }
}
