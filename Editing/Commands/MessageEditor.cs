using System;
using System.Collections.Generic;
using Std.Html.Dom;
using Std.Html.Editing.History;
using Std.Html.Editing.Images;
using Std.Html.Editing.Outgoing;
using Std.Html.Editing.Paragraphs;
using Std.Html.Style;

namespace Std.Html.Editing.Commands;

// Changes a message with commands that can be reversed.
internal sealed class MessageEditor : IDisposable
{
    public EditSession Session { get; }

    public EditHistory History { get; }

    public Document Document => Session.Document;

    public bool HasComposition => History.HasProvisionalChanges;

    // The start of the text from the input method, or null. The caret is at its end.
    public DomPosition? CompositionStart { get; private set; }

    // Whether the Tab key changes the level in a list, because nothing is between the caret and the bullet.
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

    // The text from the input method that the user has not confirmed yet, or an empty one
    private string _composition = "";

    // The root is the element that contains the whole message.
    public MessageEditor(StyleEngine styles, Element root, EditOptions? options = null, EditHistory? history = null)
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

    // Runs a command. The result tells whether this was possible.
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

    // Call this after the user has moved the caret or selected something.
    public void EndTyping()
    {
        History.EndStep();
        Session.Pending.Clear();
    }

    // Adds what the user types. Several calls form one step of the history.
    public void Type(string text)
    {
        Execute(new InsertTextCommand(text, EditStepKind.Typing));
    }

    // Displays a text from an input method at the caret, or removes it if it is empty. The user has not confirmed it yet, so it is
    // neither in the history nor in the finished message.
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

    // The finished message. The images are all that this editor added, and the hidden nodes are those that a person cannot see, although
    // their style does not tell this.
    public OutgoingMessage CreateMessage(ReadOnlySpan<EmbeddedImage> images, HashSet<Node> hiddenNodes)
    {
        var composition = _composition;
        RemoveComposition();
        var message = OutgoingMessage.Create(Session.HideNodes(hiddenNodes), images, hiddenNodes);
        if (composition.Length > 0)
        {
            // The host can save a draft at any time, and this must not disturb the user.
            SetComposition(composition);
        }

        return message;
    }
}
