using HyperText.Editing.Commands;
using HyperText.Editing.Content;
using HyperText.Layout.Positions;

namespace HyperText.Editing.Typing;

// The characters between the start of the paragraph and the caret, as the user sees them
internal sealed class TypedText
{
    private const char Space = ' ';
    private const char NoBreakSpace = '\u00A0';

    private readonly VisibleText _text;

    public Paragraph Paragraph { get; }

    // Every space is a normal one here, because the editor also uses the others to keep spaces
    // visible.
    public string Characters { get; }

    // Whether the caret is at the end of the paragraph.
    public bool IsAtEnd => Characters.Length == _text.Characters.Length;

    // Whether the word before the caret ends there.
    public bool IsAtWordEnd => IsAtEnd || char.IsWhiteSpace(_text.Characters[Characters.Length]);

    private TypedText(Paragraph paragraph, VisibleText text, int length)
    {
        Paragraph = paragraph;
        _text = text;
        Characters = text.Characters[..length].Replace(NoBreakSpace, Space);
    }

    // The result is null if something is selected, or if the message is empty.
    public static TypedText? Create(EditSession session)
    {
        if (!session.HasSelection || !session.IsCollapsed || session.Paragraphs.FindVisible(session.Start) is not { } paragraph)
        {
            return null;
        }

        var text = new VisibleText(session.Tree, paragraph);
        return new TypedText(paragraph, text, text.FindIndex(session.Start));
    }

    // The place of some of the characters, which are at least one
    public PositionRange FindPlace(int start, int end)
    {
        return new PositionRange(_text.FindStart(start), _text.FindPosition(end));
    }
}
