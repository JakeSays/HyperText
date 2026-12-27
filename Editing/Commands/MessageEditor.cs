using System;
using System.Collections.Generic;
using Std.Html.Dom;
using Std.Html.Editing.History;
using Std.Html.Editing.Images;
using Std.Html.Editing.Outgoing;
using Std.Html.Editing.Paragraphs;
using Std.Html.Editing.Typing;
using Std.Html.Parsing;
using Std.Html.Style;

namespace Std.Html.Editing.Commands;

// Changes a message with commands that can be reversed.
internal sealed class MessageEditor : IDisposable
{
    // The signatures from the host, and whether the last one of them was not empty. The user can bring an earlier one back.
    private readonly HashSet<string> _signatures = new(StringComparer.Ordinal);
    private bool _hasSignature;

    // The text from the input method that the user has not confirmed yet, or an empty one
    private string _composition = "";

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

    // Whether the user has changed or deleted the signature from the host.
    public bool HasChangedSignature => SetSignatureCommand.FindSignature(Session) is { } signature
        ? !_signatures.Contains(signature.InnerHtml)
        : _hasSignature;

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

    // Call this after the user has moved the caret or selected something. The formats for new text stay if the caret is still at the same
    // place, because many people click into the text after they have chosen a font.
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

    // Adds what the user types. Several calls form one step of the history, but an automatic change is a step of its own.
    public void Type(string text)
    {
        Execute(new InsertTextCommand(text, EditStepKind.Typing));
        if (new AutomaticFormatter(Session).FindChange(text) is { } change)
        {
            Execute(change);
        }
    }

    // Starts a new paragraph or a new line in the same one, because the user has pressed the Enter key.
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

    // Turns an address directly before the caret into a link. The result is false if there is not one.
    public bool CompleteLink()
    {
        return !HasComposition && new AutomaticFormatter(Session).FindLink() is { } link && Execute(link);
    }

    // The text between the start of the paragraph and the caret, or an empty one if something is selected
    public string GetTextBeforeCaret()
    {
        return TypedText.Create(Session)?.Characters ?? "";
    }

    // Adds, exchanges or removes the signature. If the user can have changed it, this does not always apply.
    public bool SetSignature(string markup, bool keepsChanges)
    {
        if ((keepsChanges && HasChangedSignature) || !Execute(new SetSignatureCommand(markup)))
        {
            return false;
        }

        // A signature that the reader could not see is not added.
        var signature = SetSignatureCommand.FindSignature(Session);
        _hasSignature = signature is not null;
        if (signature is not null)
        {
            _signatures.Add(signature.InnerHtml);
        }

        return true;
    }

    // The message as plain text. If the quotes are left out, only the text of the user remains.
    public string CreatePlainText(bool includesQuotes)
    {
        return new PlainTextWriter(Session, includesQuotes).Write();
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
