using System;
using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Editing.Carets;
using HyperText.Editing.Commands;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Positions;
using HyperText.Layout.Tests;
using HyperText.Parsing;
using HyperText.Style;
using HyperText.Style.Environment;
using Xunit;

namespace HyperText.Editing.Tests;

// A message for a test. In its markup, "[" and "]" are the ends of the selection.
internal sealed class EditedMessage : IDisposable
{
    private const char StartMark = '[';
    private const char EndMark = ']';

    private readonly StyleEngine _styles;

    public Document Document { get; }

    public Element Body { get; }

    // The settings of the editor for email
    public EditOptions Options { get; } = new() { SplitQuotes = true, UseCiteQuotes = true, CheckQuotes = false };

    public DocumentEditor Editor { get; }

    public EditedMessage(string markup, string styleSheet = "")
    {
        var page = $"<!DOCTYPE html><style>{styleSheet}</style><body>{markup}";
        Document = new HtmlParser(new HtmlParserOptions()).ParseDocument(page, TestContext.Current.CancellationToken).Document;
        Body = Document.Body!;
        var start = RemoveMark(StartMark);
        var end = RemoveMark(EndMark);

        // A text that only consists of marks is not a part of the message.
        if (start.Node is Text { Parent: null })
        {
            start = end;
        }

        Document.Selection.SetBaseAndExtent(start.Node, start.Offset, end.Node, end.Offset);
        _styles = new StyleEngine(Document, new StyleEnvironment(new MediaEnvironment()));
        Editor = new DocumentEditor(_styles, Body, Options);
    }

    public void Dispose()
    {
        Editor.Dispose();
        _styles.Dispose();
    }

    // Lays out the message with a font in which every letter is a square.
    public CaretFinder CreateFinder(int width, out BoxFragment page)
    {
        _styles.Update(TestContext.Current.CancellationToken);
        var tree = new LayoutTree(_styles, new AhemFontProvider(), new ImageProvider(), TestContext.Current.CancellationToken);
        page = tree.Layout(new PhysicalSize(LayoutUnit.FromPixels(width), LayoutUnit.Zero), TestContext.Current.CancellationToken);
        return new CaretFinder(Editor.Session.Tree, PageText.Create(tree, page), page, 1);
    }

    // Runs commands, compares the result, and checks what has to be true after every command.
    public static void Check(string markup, string expected, params EditCommand[] commands)
    {
        using var message = new EditedMessage(markup);
        message.Check(expected, commands);
    }

    public void Check(string expected, params EditCommand[] commands)
    {
        var message = this;
        var before = message.GetMarkup();
        foreach (var command in commands)
        {
            message.Editor.Execute(command);
        }

        Assert.Equal(expected, message.GetMarkup());
        message.CheckTree();

        // A command that only selects something is not a step.
        if (!message.Editor.History.CanUndo)
        {
            return;
        }

        while (message.Editor.History.CanUndo)
        {
            message.Editor.History.Undo();
        }

        Assert.Equal(before, message.GetMarkup());
        while (message.Editor.History.CanRedo)
        {
            message.Editor.History.Redo();
        }

        Assert.Equal(expected, message.GetMarkup());
    }

    public string GetMarkup()
    {
        var selection = Document.Selection;
        var anchor = selection.Anchor!.Value;
        var focus = selection.Focus!.Value;
        var copy = (Element)Body.Clone(true);
        if (anchor.CompareTo(focus) <= 0)
        {
            InsertMark(copy, focus, EndMark);
            InsertMark(copy, anchor, StartMark);
        }
        else
        {
            InsertMark(copy, anchor, EndMark);
            InsertMark(copy, focus, StartMark);
        }

        return copy.InnerHtml;
    }

    // The tree has to survive being turned into markup and parsed again.
    public void CheckTree()
    {
        var markup = Body.InnerHtml;
        var parsed = new HtmlParser(new HtmlParserOptions()).ParseDocument("<!DOCTYPE html><body>" + markup, TestContext.Current.CancellationToken).Document;
        Assert.Equal(markup, parsed.Body!.InnerHtml);
        foreach (var node in Body.Descendants)
        {
            Assert.False(node is Text { Length: 0 }, "The message contains an empty text.");
        }
    }

    private DomPosition RemoveMark(char mark)
    {
        foreach (var node in Body.Descendants)
        {
            if (node is not Text text || text.Data.IndexOf(mark) is not (>= 0 and var offset))
            {
                continue;
            }

            if (text.Length > 1)
            {
                text.DeleteText(offset, 1);
                return new DomPosition(text, offset);
            }

            var position = DomPosition.GetBefore(text);
            text.Remove();
            return position;
        }

        throw new ArgumentException($"The markup does not contain '{mark}'.");
    }

    // The copy has the same structure, so the path to the position leads to the right place there.
    private void InsertMark(Element copy, DomPosition position, char mark)
    {
        var path = new Stack<int>();
        for (var node = position.Node; node != Body; node = node.Parent!)
        {
            path.Push(node.GetIndex());
        }

        Node target = copy;
        foreach (var index in path)
        {
            target = target.ChildNodes[index]!;
        }

        if (target is Text text)
        {
            text.InsertText(position.Offset, mark.ToString());
        }
        else
        {
            var container = (ContainerNode)target;
            var reference = position.Offset < container.GetLength()
                ? container.ChildNodes[position.Offset]
                : null;
            container.InsertBefore(copy.Document.CreateText(mark.ToString()), reference);
        }
    }
}
