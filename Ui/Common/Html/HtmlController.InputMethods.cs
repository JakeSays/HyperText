using System.Text;
using HyperText.Ui.Common.Geometry;

namespace HyperText.Ui.Common.Html;

// Input methods, for example for Japanese. They replace the text at the caret until the user
// confirms it. The editor uses this for the message, and the viewer for text fields.
public abstract partial class HtmlController
{
    // Whether the user can type at the moment, so that the control needs an input method.
    internal virtual bool AcceptsText => false;

    // The last place of the caret. The window of an input method stays there if the caret is not
    // visible.
    internal virtual ViewRect LastCaretBounds => default;

    // The text around the caret, and the part of it that is selected
    internal virtual string FindSurroundingText(out int start, out int end)
    {
        start = 0;
        end = 0;
        return "";
    }

    // Displays a text that is not confirmed yet, or removes it.
    internal virtual void SetComposition(string text)
    {
    }

    private protected static string RemoveControlCharacters(string? text)
    {
        var result = new StringBuilder();
        foreach (var character in text ?? "")
        {
            if (!char.IsControl(character))
            {
                result.Append(character);
            }
        }

        return result.ToString();
    }
}
