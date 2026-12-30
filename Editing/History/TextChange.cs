using HyperText.Dom;

namespace HyperText.Editing.History;

// Another text in a part of a node
internal sealed class TextChange : EditChange
{
    private const int OverheadSize = 80;

    private readonly CharacterData _node;
    private readonly int _offset;
    private readonly string _removedText;
    private readonly string _insertedText;

    public override long Size => OverheadSize + ((long)(_removedText.Length + _insertedText.Length) * sizeof(char));

    public TextChange(CharacterData node, int offset, string removedText, string insertedText)
    {
        _node = node;
        _offset = offset;
        _removedText = removedText;
        _insertedText = insertedText;
    }

    public override void Undo()
    {
        _node.ReplaceText(_offset, _insertedText.Length, _removedText);
    }

    public override void Redo()
    {
        _node.ReplaceText(_offset, _removedText.Length, _insertedText);
    }
}
