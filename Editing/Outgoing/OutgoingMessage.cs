using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;
using Std.Html.Dom;
using Std.Html.Editing.Cleaning;
using Std.Html.Editing.Commands;
using Std.Html.Editing.Content;
using Std.Html.Editing.Images;
using Std.Html.Parsing;

namespace Std.Html.Editing.Outgoing;

/// <summary>
/// A finished message for sending or for saving. It never changes, so the user can go on writing. Building the mail out of its parts is
/// the work of the host.
/// </summary>
public sealed class OutgoingMessage
{
    /// <summary>The complete document. The mail has to declare the charset UTF-8 for it, or encode it accordingly.</summary>
    public string Html { get; }

    /// <summary>
    /// The same content for programs that do not support HTML. Quoted lines start with <c>&gt;</c>, and the address of a link is
    /// behind its text. Each line ends with a single line feed, and long lines are not wrapped.
    /// </summary>
    public string PlainText { get; }

    /// <summary>The pictures that were added in the editor. The mail has to contain them, together with their content ID.</summary>
    public ImmutableArray<EmbeddedImage> EmbeddedImages { get; }

    /// <summary>
    /// The content IDs of pictures that the message refers to, but that came with the original or with a draft. The host has their files
    /// and has to add them to the mail.
    /// </summary>
    public ImmutableArray<string> ReferencedContentIds { get; }

    /// <summary>
    /// Whether <see cref="Html" /> contains text that the user cannot see at the moment. This is only possible with
    /// <see cref="QuotedCss.KeepOriginal" />. If the user has deleted something there, a hidden copy of it can still be in the message.
    /// </summary>
    public bool HasHiddenContent { get; }

    private OutgoingMessage(
        string html,
        string plainText,
        ImmutableArray<EmbeddedImage> embeddedImages,
        ImmutableArray<string> referencedContentIds,
        bool hasHiddenContent)
    {
        Html = html;
        PlainText = plainText;
        EmbeddedImages = embeddedImages;
        ReferencedContentIds = referencedContentIds;
        HasHiddenContent = hasHiddenContent;
    }

    // The pictures are all that the editor has ever added to the message. Many of them can be gone from the text. The hidden nodes are
    // the texts and pictures that the user cannot see.
    internal static OutgoingMessage Create(EditSession session, ReadOnlySpan<EmbeddedImage> images, HashSet<Node> hiddenNodes)
    {
        var unusedSheets = FindUnusedSheets(session);
        var addresses = ImageAddresses.FindAll(session.Root);
        foreach (var sheet in MessageParts.FindSheets(session.Document))
        {
            if (!unusedSheets.Contains(sheet))
            {
                addresses.UnionWith(ImageAddresses.FindAll(sheet));
            }
        }

        var embeddedImages = ImmutableArray.CreateBuilder<EmbeddedImage>();
        foreach (var image in images)
        {
            if (addresses.Remove(image.Address))
            {
                embeddedImages.Add(image);
            }
        }

        var contentIds = ImmutableArray.CreateBuilder<string>();
        foreach (var address in addresses)
        {
            if (address.StartsWith(EmbeddedImage.Scheme, StringComparison.OrdinalIgnoreCase))
            {
                contentIds.Add(Uri.UnescapeDataString(address[EmbeddedImage.Scheme.Length..]));
            }
        }

        return new OutgoingMessage(
            CreateHtml(session.Document, unusedSheets),
            new PlainTextWriter(session).Write(),
            embeddedImages.DrainToImmutable(),
            contentIds.DrainToImmutable(),
            HasText(hiddenNodes));
    }

    private static bool HasText(HashSet<Node> nodes)
    {
        foreach (var node in nodes)
        {
            if (node is Text text && !string.IsNullOrWhiteSpace(text.Data))
            {
                return true;
            }
        }

        return false;
    }

    // The style sheets of quotes that the user has deleted
    private static List<Element> FindUnusedSheets(EditSession session)
    {
        var classes = MessageParts.FindScopeClasses(session.Root);
        return MessageParts.FindSheets(session.Document).FindAll(sheet =>
        {
            var text = sheet.GetChildText();
            foreach (var name in classes)
            {
                if (MessageParts.HasScopeClass(text, name))
                {
                    return false;
                }
            }

            // A style sheet that only defines fonts and the like can belong to any quote.
            return classes.Count == 0 || text.Contains(MessageParts.ScopeClassPrefix, StringComparison.Ordinal);
        });
    }

    private static string CreateHtml(Document document, List<Element> unusedSheets)
    {
        var output = new StringBuilder();
        MessageMarkup.AppendDoctype(document.DocumentType, output);
        if (document.DocumentElement is not { } root)
        {
            return output.ToString();
        }

        var markup = root.OuterHtml;
        foreach (var sheet in unusedSheets)
        {
            // The user can undo the deletion, so the style sheet has to stay in the document.
            var text = sheet.OuterHtml;
            var index = markup.IndexOf(text, StringComparison.Ordinal);
            markup = markup.Remove(index, text.Length);
        }

        return output.Append(markup).ToString();
    }
}
