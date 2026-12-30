using HyperText.Layout.Text;

namespace HyperText.Editing.Content;

// Finds the words before and after a place in a text. Spaces beside the place belong to the word.
internal static class TextWords
{
    // The start of the word before the index
    public static int FindStart(string text, int index)
    {
        var start = index;
        while (start > 0 && char.IsWhiteSpace(text[start - 1]))
        {
            start--;
        }

        return start == 0
            ? 0
            : WordRules.Find(text, start - 1).Start;
    }

    // The end of the word after the index
    public static int FindEnd(string text, int index)
    {
        var end = index;
        while (end < text.Length && char.IsWhiteSpace(text[end]))
        {
            end++;
        }

        return end == text.Length
            ? end
            : WordRules.FindEnd(text, end);
    }

    // The start of the next word, or the end of the text
    public static int FindNextStart(string text, int index)
    {
        var end = char.IsWhiteSpace(text[index])
            ? index
            : WordRules.FindEnd(text, index);
        while (end < text.Length && char.IsWhiteSpace(text[end]))
        {
            end++;
        }

        return end;
    }
}
