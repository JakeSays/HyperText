using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Dom;
using HyperText.Editing.Commands;
using HyperText.Editing.Content;
using HyperText.Editing.Images;
using HyperText.Editing.Output;

namespace HyperText.Editing.Email;

/// <summary>
/// A finished message for sending or for saving. It never changes, so the user can go on writing.
/// Building the mail out of its parts is the work of the host.
/// </summary>
public sealed class OutgoingMessage
{
    /// <summary>
    /// The complete document. The mail has to declare the charset UTF-8 for it, or encode it
    /// accordingly.
    /// </summary>
    public string Html { get; }

    /// <summary>
    /// The same content for programs that do not support HTML. Quoted lines start with <c>&gt;</c>,
    /// and the URI of a link is behind its text. Each line ends with a single line feed, and long
    /// lines are not wrapped.
    /// </summary>
    public string PlainText { get; }

    /// <summary>
    /// The pictures that were added in the editor. The mail has to contain them, together with
    /// their content ID.
    /// </summary>
    public ImmutableArray<EmbeddedImage> EmbeddedImages { get; }

    /// <summary>
    /// The content IDs of pictures that the message refers to, but that came with the original or
    /// with a draft. The host has their files and has to add them to the mail.
    /// </summary>
    public ImmutableArray<string> ReferencedContentIds { get; }

    /// <summary>
    /// Whether <see cref="Html" /> contains text that the user cannot see at the moment. This is
    /// only possible with <see cref="QuotedCss.KeepOriginal" />. If the user has deleted something
    /// there, a hidden copy of it can still be in the message.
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

    // The pictures are all that the editor has ever added to the message. Many of them can be gone
    // from the text. The hidden nodes are the texts and pictures that a person cannot see, although
    // their style does not show this.
    internal static OutgoingMessage Create(DocumentEditor editor, ReadOnlySpan<EmbeddedImage> images, HashSet<Node> hiddenNodes)
    {
        // The host can save a draft at any time, and this must not disturb the user.
        var composition = editor.SuspendComposition();
        var message = Create(editor.Session.HideNodes(hiddenNodes), images, hiddenNodes);
        editor.SetComposition(composition);
        return message;
    }

    private static OutgoingMessage Create(EditSession session, ReadOnlySpan<EmbeddedImage> images, HashSet<Node> hiddenNodes)
    {
        var unusedSheets = DocumentWriter.FindUnusedSheets(session);
        var uris = ImageUris.FindAll(session.Root);
        foreach (var sheet in DocumentParts.FindSheets(session.Document))
        {
            if (!unusedSheets.Contains(sheet))
            {
                uris.UnionWith(ImageUris.FindAll(sheet));
            }
        }

        var embeddedImages = ImmutableArray.CreateBuilder<EmbeddedImage>();
        foreach (var image in images)
        {
            if (uris.Remove(image.Uri))
            {
                embeddedImages.Add(image);
            }
        }

        var contentIds = ImmutableArray.CreateBuilder<string>();
        foreach (var uri in uris)
        {
            if (uri.StartsWith(EmbeddedImage.Scheme, StringComparison.OrdinalIgnoreCase))
            {
                contentIds.Add(Uri.UnescapeDataString(uri[EmbeddedImage.Scheme.Length..]));
            }
        }

        return new OutgoingMessage(
            DocumentWriter.Write(session.Document, unusedSheets),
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
}
