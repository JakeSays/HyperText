using HyperText.Editing.Commands;

namespace HyperText.Editing.Typing;

// Exchanges the last characters before the caret. The new text looks like the first of them.
internal sealed class ReplaceBeforeCaretCommand : EditCommand
{
    private readonly int _length;
    private readonly string _text;

    internal override bool IsAllowedInPlainText => true;

    public ReplaceBeforeCaretCommand(int length, string text)
    {
        _length = length;
        _text = text;
    }

    internal override bool CanExecute(DocumentEditor editor)
    {
        return TypedText.Create(editor.Session)?.Characters.Length >= _length;
    }

    internal override void Execute(DocumentEditor editor)
    {
        var text = TypedText.Create(editor.Session)!;
        var end = text.Characters.Length;
        new ReplaceCommand([text.FindPlace(end - _length, end)], _text, true).Execute(editor);
    }
}
