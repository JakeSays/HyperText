using System;
using System.Collections.Generic;
using System.Text;
using HyperText.Dom;
using HyperText.Editing.Cleaning;
using HyperText.Editing.Commands;
using HyperText.Editing.Content;
using HyperText.Editing.Images;
using HyperText.Parsing;

namespace HyperText.Editing.Output;

// Creates the HTML text of a finished document.
internal static class DocumentWriter
{
    // The pictures are all that the editor has ever added. The text contains their files, so the document does not need any others.
    public static string Write(EditSession session, ReadOnlySpan<EmbeddedImage> images)
    {
        var markup = Write(session.Document, FindUnusedSheets(session));
        foreach (var image in images)
        {
            // Many of them can be gone from the text.
            if (markup.Contains(image.Address, StringComparison.Ordinal))
            {
                markup = markup.Replace(image.Address, image.CreateDataAddress(), StringComparison.Ordinal);
            }
        }

        return markup;
    }

    // The addresses of the pictures stay as they are here.
    public static string Write(Document document, List<Element> unusedSheets)
    {
        var output = new StringBuilder();
        DocumentMarkup.AppendDoctype(document.DocumentType, output);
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

    // The style sheets of quotes that the user has deleted
    public static List<Element> FindUnusedSheets(EditSession session)
    {
        var classes = DocumentParts.FindScopeClasses(session.Root);
        return DocumentParts.FindSheets(session.Document).FindAll(sheet =>
        {
            var text = sheet.GetChildText();
            foreach (var name in classes)
            {
                if (DocumentParts.HasScopeClass(text, name))
                {
                    return false;
                }
            }

            // A style sheet that only defines fonts and the like can belong to any quote.
            return classes.Count == 0 || text.Contains(DocumentParts.ScopeClassPrefix, StringComparison.Ordinal);
        });
    }
}
