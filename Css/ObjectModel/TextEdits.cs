using System.Collections.Generic;
using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.ObjectModel;

// Several changes of a text at the same time. All places are those in the text before the changes.
internal sealed class TextEdits
{
    // In the order of the text. They do not overlap.
    private readonly List<TextEdit> _edits = [];

    public void Remove(CssSourceRange range)
    {
        Add(range, "");
    }

    public void Replace(CssSourceRange range, string text)
    {
        Add(range, text);
    }

    public void Insert(int position, string text)
    {
        Add(new CssSourceRange(position, position), text);
    }

    // The new text must not end the "<style>" element that contains it.
    public void ProtectEndTags()
    {
        for (var i = 0; i < _edits.Count; i++)
        {
            _edits[i] = new TextEdit(_edits[i].Range, InsertedText.ProtectEndTag(_edits[i].Text));
        }
    }

    // Returns a part of the text after the changes. All of them are in this part.
    public string Apply(string text, CssSourceRange part)
    {
        var output = new StringBuilder(part.End - part.Start);
        var position = part.Start;
        foreach (var edit in _edits)
        {
            // Two removed parts can both include the space between them.
            if (edit.Range.Start > position)
            {
                output.Append(text, position, edit.Range.Start - position);
            }

            output.Append(edit.Text);
            position = int.Max(position, edit.Range.End);
        }

        return output.Append(text, position, part.End - position).ToString();
    }

    private void Add(CssSourceRange range, string text)
    {
        var index = _edits.Count;
        while (index > 0 && range.Start < _edits[index - 1].Range.Start)
        {
            index--;
        }

        _edits.Insert(index, new TextEdit(range, text));
    }
}
