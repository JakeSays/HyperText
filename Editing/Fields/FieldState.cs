namespace HyperText.Editing.Fields;

// The text of a field and the selection in it at one time
internal sealed class FieldState
{
    public string Text { get; }

    // Where the selection started
    public int Anchor { get; }

    // The end of the selection that moves, or the place of the caret
    public int Focus { get; }

    // The number of bytes in the memory. The object itself is small, but not free.
    public long Size
    {
        get
        {
            const int ObjectSize = 64;
            return ObjectSize + (sizeof(char) * (long)Text.Length);
        }
    }

    public FieldState(string text, int anchor, int focus)
    {
        Text = text;
        Anchor = anchor;
        Focus = focus;
    }
}
