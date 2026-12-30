using HyperText.Dom;
using HyperText.Editing.Commands;
using HyperText.Editing.Content;
using HyperText.Editing.History;
using HyperText.Parsing;

namespace HyperText.Editing.Email;

// Adds the signature between the text and the quoted original, or exchanges it, or removes it.
internal sealed class SetSignatureCommand : ContentCommand
{
    // The markup is that of a clean copy, or empty.
    private readonly string _markup;

    internal override bool IsAllowedInPlainText => true;

    public SetSignatureCommand(string markup)
    {
        _markup = markup;
    }

    // The element with the signature, or null
    public static Element? FindSignature(EditSession session)
    {
        return DocumentParts.Find(session.Root, DocumentParts.SignatureClass);
    }

    protected override bool CanChange(EditSession session)
    {
        return _markup.Length > 0 || FindSignature(session) is not null;
    }

    protected override EditStepKind FindKind(EditSession session)
    {
        return EditStepKind.Preparation;
    }

    protected override void Change(EditSession session)
    {
        session.EnsureParagraph(session.Start);
        var selection = new SelectionHolder(session);
        var signature = FindSignature(session);
        if (_markup.Length == 0)
        {
            Remove(session, signature!);
        }
        else if (signature is null)
        {
            Add(session);
        }
        else
        {
            signature.InnerHtml = _markup;
        }

        selection.Restore();
    }

    // Empty lines separate the signature from the text and from the original.
    private void Add(EditSession session)
    {
        var signature = session.Document.CreateElement(HtmlTag.Div);
        signature.SetAttribute(HtmlAttribute.Class, DocumentParts.SignatureClass);
        signature.InnerHtml = _markup;
        var original = DocumentParts.Find(session.Root, DocumentParts.QuoteClass);
        var container = original?.Parent ?? session.Root;
        container.InsertBefore(signature, original);
        session.ApplyDefaultFormat(signature);
        if (session.Paragraphs.FindFirstIn(signature) is not { } first)
        {
            // It does not contain anything that the reader could see.
            signature.Remove();
            return;
        }

        var previous = session.Paragraphs.FindPrevious(first);
        if (previous is null)
        {
            AddLine(session, container, signature);
        }

        var isSeparated = previous is { IsEmpty: true } && session.Paragraphs.FindPrevious(previous) is not null;
        if (!isSeparated)
        {
            AddLine(session, container, signature);
        }

        if (original is not null)
        {
            AddLine(session, container, original);
        }
    }

    private static void AddLine(EditSession session, ContainerNode container, Element next)
    {
        var line = session.CreateLine();
        container.InsertBefore(line, next);
        session.ApplyDefaultFormat(line);
    }

    // One of the empty lines around the signature is not necessary anymore.
    private static void Remove(EditSession session, Element signature)
    {
        var previous = signature.PreviousSibling;
        var next = signature.NextSibling;
        signature.Remove();
        if (!IsEmptyLine(session, previous))
        {
            return;
        }

        if (IsEmptyLine(session, next))
        {
            next!.Remove();
        }
        else if (next is null && previous!.PreviousSibling is not null)
        {
            previous.Remove();
        }
    }

    private static bool IsEmptyLine(EditSession session, Node? node)
    {
        return node is Element element && session.Paragraphs.FindFirstIn(element) is { IsEmpty: true } line && line.Block == element;
    }
}
