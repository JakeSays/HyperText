using System;
using HyperText.Dom;
using HyperText.Editing.History;
using HyperText.Editing.Images;
using HyperText.Editing.Output;
using HyperText.Editing.Paragraphs;
using HyperText.Editing.Typing;
using HyperText.Style;

namespace HyperText.Editing.Commands;

// Changes a document with commands that can be reversed.
internal sealed class DocumentEditor : IDisposable
{
    // The text from the input method that the user has not confirmed yet, or an empty one
    private string _composition = "";

    public EditSession Session { get; }

    public EditHistory History { get; }

    public Document Document => Session.Document;

    public bool HasComposition => History.HasProvisionalChanges;

    // The start of the text from the input method, or null. The caret is at its end.
    public DomPosition? CompositionStart { get; private set; }

    // Whether the Tab key changes the level in a list, because nothing is between the caret and the
    // bullet.
    public bool IsAtStartOfItem
    {
        get
        {
            var lists = new ListEditor(Session);
            return Session.Paragraphs.FindVisible(Session.Start) is { } paragraph
                && lists.FindItem(paragraph) is { } item
                && (!Session.IsCollapsed || (paragraph.FindIndex(Session.Start) == 0 && lists.IsFirstInItem(paragraph, item)));
        }
    }

    // Whether the user does not see any text, picture, table or line in the message.
    public bool IsEmpty
    {
        get
        {
            for (var paragraph = Session.Paragraphs.FindFirst(); paragraph is not null; paragraph = Session.Paragraphs.FindNext(paragraph))
            {
                var isInTable = Session.Tree.FindFrame(paragraph.Block) != Session.Root;
                if (isInTable || !string.IsNullOrWhiteSpace(paragraph.GetText()))
                {
                    return false;
                }
            }

            return true;
        }
    }

    // The root is the element that contains the whole text.
    public DocumentEditor(StyleEngine styles, Element root, EditOptions? options = null, EditHistory? history = null)
    {
        Session = new EditSession(styles, root, options ?? new EditOptions());
        History = history ?? new EditHistory(root.Document);
    }

    public void Dispose()
    {
        History.Dispose();
    }

    public bool CanExecute(EditCommand command)
    {
        var isAllowed = Session.Options.AllowFormatting || command.IsAllowedInPlainText;
        return isAllowed && !History.IsRunning && command.CanExecute(this);
    }

    // Runs a command. The result is true if this was possible.
    public bool Execute(EditCommand command)
    {
        if (!CanExecute(command))
        {
            return false;
        }

        command.Execute(this);
        Session.Pending.KeepOnly(Session.Start);
        return true;
    }

    // Call this after the user has moved the caret or selected something. The formats for new text
    // stay if the caret is still at the same place, because many people click into the text after
    // they have chosen a font.
    public void EndTyping()
    {
        History.EndStep();
        if (Session.Pending.Place is { } place && Session.IsCollapsed && Session.IsSamePlace(place, Session.Start))
        {
            Session.Pending.MoveTo(Session.Start);
        }
        else
        {
            Session.Pending.Clear();
        }
    }

    // Adds what the user types. Several calls form one step of the history, but an automatic change
    // is a step of its own.
    public void Type(string text)
    {
        Execute(new InsertTextCommand(text, EditStepKind.Typing));
        if (new AutomaticFormatter(Session).FindChange(text) is { } change)
        {
            Execute(change);
        }
    }

    // Starts a new paragraph or a new line in the same one, because the user has pressed the Enter
    // key.
    public void TypeLineEnd(bool isParagraph)
    {
        CompleteLink();
        var change = new AutomaticFormatter(Session).FindWordChange();
        if (!isParagraph)
        {
            Execute(EditCommands.InsertLineBreak);
        }
        else if (new AutomaticFormatter(Session).FindHorizontalLine() is not { } line || !Execute(line))
        {
            Execute(EditCommands.InsertParagraph);
        }

        if (change is not null)
        {
            // The new line exists already, so its text does not get the format of the word.
            Execute(change);
        }
    }

    // Turns an address directly before the caret into a link. The result is false if there is not
    // one.
    public bool CompleteLink()
    {
        return !HasComposition && new AutomaticFormatter(Session).FindLink() is { } link && Execute(link);
    }

    // The text between the start of the paragraph and the caret, or an empty one if something is
    // selected
    public string GetTextBeforeCaret()
    {
        return TypedText.Create(Session)?.Characters ?? "";
    }

    // The finished document. The images are all that this editor added, and their files become a
    // part of the text.
    public string CreateHtml(ReadOnlySpan<EmbeddedImage> images)
    {
        var composition = SuspendComposition();
        var html = DocumentWriter.Write(Session, images);
        SetComposition(composition);
        return html;
    }

    // The document as plain text. If the quotes of a reply are left out, only the text of the user
    // remains.
    public string CreatePlainText(bool includesQuotes)
    {
        return new PlainTextWriter(Session, includesQuotes).Write();
    }

    // Displays a text from an input method at the caret, or removes it if it is empty. The user has
    // not confirmed it yet, so it is neither in the history nor in the finished document.
    public void SetComposition(string text)
    {
        RemoveComposition();
        if (text.Length == 0 || !Session.HasSelection)
        {
            return;
        }

        History.RunProvisionally(() =>
        {
            new ContentRemover(Session).RemoveSelection();
            new TextInserter(Session).Insert(text);
        });
        _composition = text;
        var end = Session.Start;
        CompositionStart = end.Node is Text && end.Offset >= text.Length
            ? new DomPosition(end.Node, end.Offset - text.Length)
            : null;
    }

    public void RemoveComposition()
    {
        CompositionStart = null;
        _composition = "";
        History.RemoveProvisionalChanges();
    }

    // Removes the text from the input method and returns it. The caller displays it again after
    // reading the document.
    public string SuspendComposition()
    {
        var composition = _composition;
        RemoveComposition();
        return composition;
    }
}
