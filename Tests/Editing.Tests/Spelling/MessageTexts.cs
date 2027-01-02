using System.Collections.Generic;
using HyperText.Dom;

namespace HyperText.Editing.Tests.Spelling;

// All texts of a message. The editor only checks those that the user can see.
internal static class MessageTexts
{
    public static List<Text> FindAll(EditedMessage message)
    {
        var texts = new List<Text>();
        foreach (var node in message.Body.Descendants)
        {
            if (node is Text text)
            {
                texts.Add(text);
            }
        }

        return texts;
    }
}
