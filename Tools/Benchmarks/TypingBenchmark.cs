using System.Collections.Generic;
using System.Threading;
using HyperText.Dom;
using HyperText.Editing.Carets;
using HyperText.Editing.Cleaning;
using HyperText.Editing.Commands;
using HyperText.Editing.State;
using HyperText.Fuzzer;
using HyperText.Painting.Pages;
using HyperText.Parsing;

namespace HyperText.Benchmarks;

// Measures the time between an input of the user and the next picture, in a draft with the content
// of a message.
internal sealed class TypingBenchmark
{
    private const int PlaceCount = 3;
    private const int KeyCount = 15;
    private const string Words = "words of a user ";
    private const string PastedMarkup = "<p>Some <b>pasted</b> words</p><p>and more of them</p>";

    private readonly HtmlParser _parser = new(new HtmlParserOptions());

    // The result is null if the message does not have any text.
    public StageClock? Measure(Seed message)
    {
        using var renderer = PageBenchmark.CreateRenderer(CreateDraft(message));
        PageBenchmark.Render(renderer);
        var body = renderer.Styles.Document.Body!;
        using var editor = new DocumentEditor(renderer.Styles, body, new EditOptions());
        var texts = FindTexts(body);
        if (texts.Count == 0)
        {
            return null;
        }

        var clock = new StageClock();
        for (var place = 0; place < PlaceCount; place++)
        {
            var text = texts[texts.Count * (place + 1) / (PlaceCount + 1)];
            editor.Session.SetCaret(DomPosition.Create(text, text.Length / 2));
            MeasurePlace(editor, renderer, clock);
        }

        return clock;
    }

    // Each step ends with the message as it was before, apart from the typed words.
    private static void MeasurePlace(DocumentEditor editor, PageRenderer renderer, StageClock clock)
    {
        for (var i = 0; i < KeyCount; i++)
        {
            clock.Start();
            editor.Type(Words[i % Words.Length].ToString());
            Finish(editor, renderer);
            clock.End("key press");
        }

        clock.Start();
        editor.TypeLineEnd(true);
        Finish(editor, renderer);
        clock.End("Enter");
        editor.Execute(EditCommands.Undo);
        Finish(editor, renderer);
        clock.End("undo of Enter");
        editor.Execute(new InsertContentCommand(PastedMarkup));
        Finish(editor, renderer);
        clock.End("paste");
        editor.Execute(EditCommands.Undo);
        Finish(editor, renderer);
        clock.End("undo of paste");
    }

    // Everything that the control does after a change
    private static void Finish(DocumentEditor editor, PageRenderer renderer)
    {
        _ = new EditorState(editor);
        var page = PageBenchmark.Render(renderer);
        if (editor.Document.Selection.Focus is { } focus)
        {
            new CaretFinder(editor.Session.Tree, page.Text, page.Root, 1).Find(new CaretPosition(focus));
        }
    }

    private Document CreateDraft(Seed message)
    {
        var markup = HtmlDecoder.Decode(message.Bytes, message.Charset).Text;
        var original = _parser.ParseDocument(markup, CancellationToken.None).Document;
        using var renderer = PageBenchmark.CreateRenderer(original);
        var page = PageBenchmark.Render(renderer);
        var content = new ContentCleaner(renderer.Styles, page, renderer.Images.Selector).CreateCopy(CancellationToken.None);
        return _parser.ParseDocument($"<!DOCTYPE html><body>{content.InnerHtml}</body>", CancellationToken.None).Document;
    }

    private static List<Text> FindTexts(Element body)
    {
        const int MinimumLength = 10;
        var texts = new List<Text>();
        foreach (var node in body.Descendants)
        {
            if (node is Text { Length: >= MinimumLength } text && !string.IsNullOrWhiteSpace(text.Data))
            {
                texts.Add(text);
            }
        }

        return texts;
    }
}
