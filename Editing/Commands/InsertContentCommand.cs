using System;
using System.Text;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Content;
using HyperText.Parsing;

namespace HyperText.Editing.Commands;

// Replaces the selection by formatted content.
internal sealed class InsertContentCommand : ContentCommand
{
    // The markup is that of a clean copy. If the message is a plain text, the copy is one, too.
    private readonly string _markup;

    internal override bool IsAllowedInPlainText => true;

    public InsertContentCommand(string markup)
    {
        _markup = markup;
    }

    // The number of levels in the content, and one more for a paragraph around it. If the message
    // has enough room anyway, this is only an upper limit, because it is much faster.
    public static int CountLevels(EditSession session, string markup)
    {
        const char TagStart = '<';
        var maximum = markup.AsSpan().Count(TagStart) + 1;
        return session.Tree.Depth + maximum <= session.Options.MaximumTreeDepth
            ? maximum
            : NestingLevels.FindDeepest(CreateContent(session.Document, markup)) + 1;
    }

    internal override int CountAddedLevels(EditSession session)
    {
        return CountLevels(session, _markup);
    }

    protected override void Change(EditSession session)
    {
        new ContentRemover(session).RemoveSelection();
        Insert(session, _markup);
    }

    // Adds the content at the caret.
    public static void Insert(EditSession session, string markup)
    {
        var content = CreateContent(session.Document, markup);
        if (session.Paragraphs.FindVisible(session.Start)?.Block is PreformattedElement)
        {
            // Such text looks the same everywhere, and its element cannot contain blocks.
            InsertLines(session, content);
            return;
        }

        new ContentInserter(session).Insert(content);
    }

    private static DocumentFragment CreateContent(Document document, string markup)
    {
        var container = document.CreateElement(HtmlTag.Div);
        container.InnerHtml = markup;
        var content = document.CreateFragment();
        while (container.FirstChild is { } child)
        {
            content.AppendChild(child);
        }

        return content;
    }

    // Adds the text and the images, with a line for each paragraph.
    private static void InsertLines(EditSession session, DocumentFragment content)
    {
        // The number of line breaks before the next text. At the end of the content, they do not
        // matter.
        var breakCount = 0;
        var isStart = true;
        foreach (var node in content.Descendants)
        {
            switch (node)
            {
                case LineBreakElement:
                    breakCount++;
                    break;
                case ImageElement image:
                    AddBreaks();
                    new TextInserter(session).InsertSymbol((Element)image.Clone(false));
                    break;
                case Element element when BlockTags.IsBlock(element) && !isStart:
                    breakCount = int.Max(1, breakCount);
                    break;
                case Text { PreviousSibling: Element previous } blank when BlockTags.IsBlock(previous) && string.IsNullOrWhiteSpace(blank.Data):
                    break;
                case Text text when CollapseSpaces(text.Data, breakCount > 0 || isStart) is { Length: > 0 } line:
                    AddBreaks();
                    new TextInserter(session).Insert(line);
                    break;
                default:
                    break;
            }
        }

        void AddBreaks()
        {
            for (var i = 0; i < breakCount; i++)
            {
                new LineEditor(session).InsertBreak();
            }

            breakCount = 0;
            isStart = false;
        }
    }

    // The text as it looks outside of preformatted text. At the start of a line, spaces are not
    // visible.
    private static string CollapseSpaces(string text, bool isLineStart)
    {
        const char Space = ' ';
        var output = new StringBuilder();
        var isAfterSpace = isLineStart;
        foreach (var character in text)
        {
            var isSpace = character is Space or '\t' or '\n' or '\r' or '\f';
            if (!isSpace)
            {
                output.Append(character);
            }
            else if (!isAfterSpace)
            {
                output.Append(Space);
            }

            isAfterSpace = isSpace;
        }

        return output.ToString();
    }
}
