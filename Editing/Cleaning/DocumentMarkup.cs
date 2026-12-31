using System.Collections.Generic;
using System.Text;
using HyperText.Dom;
using HyperText.Editing.Content;
using HyperText.Parsing;

namespace HyperText.Editing.Cleaning;

// Creates the text of a document for the editor.
internal static class DocumentMarkup
{
    // The content is a clean copy of another document.
    public static string Create(DocumentFragment content)
    {
        const string Start = "<html><head><meta charset=\"utf-8\">";
        const string Middle = "</head><body>";
        const string End = "</body></html>";
        var output = new StringBuilder();
        AppendDoctype(content.Document.DocumentType, output);
        output.Append(Start);
        foreach (var sheet in RemoveSheets(content))
        {
            output.Append(sheet.OuterHtml);
        }

        return output.Append(Middle)
            .Append(content.InnerHtml)
            .Append(End)
            .ToString();
    }

    // Removes the style sheets of a copy with its original CSS, because they belong into the head
    // of the document.
    private static List<Element> RemoveSheets(DocumentFragment content)
    {
        var sheets = new List<Element>();
        foreach (var node in content.Descendants)
        {
            if (node is Element element && DocumentParts.IsSheet(element))
            {
                sheets.Add(element);
            }
        }

        sheets.ForEach(static sheet => sheet.Remove());
        return sheets;
    }

    // The original was made for the rules that its doctype selects, so the new document needs the
    // same one.
    public static void AppendDoctype(DocumentType? doctype, StringBuilder output)
    {
        const char Quote = '"';
        const string PublicKeyword = " PUBLIC ";
        const string SystemKeyword = " SYSTEM ";
        if (doctype is null)
        {
            return;
        }

        output.Append("<!DOCTYPE ").Append(doctype.Name);
        if (doctype.PublicId.Length > 0)
        {
            output.Append(PublicKeyword).Append(Quote).Append(doctype.PublicId).Append(Quote);
        }

        if (doctype.SystemId.Length > 0)
        {
            var separator = doctype.PublicId.Length > 0
                ? " "
                : SystemKeyword;
            output.Append(separator).Append(Quote).Append(doctype.SystemId).Append(Quote);
        }

        output.Append('>');
    }
}
