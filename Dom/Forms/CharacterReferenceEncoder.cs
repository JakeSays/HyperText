using System.Buffers;
using System.Globalization;
using System.Text;

namespace HyperText.Dom.Forms;

// Converts text into an old encoding. A character that the encoding lacks becomes a reference such
// as "&#8364;".
internal static class CharacterReferenceEncoder
{
    public static byte[] GetBytes(string text, Encoding encoding)
    {
        var output = new ArrayBufferWriter<byte>(text.Length + 1);
        foreach (var part in EncodedPart.Split(text, encoding))
        {
            var bytes = part.MissingCharacter is { } character
                ? Encoding.ASCII.GetBytes(string.Create(CultureInfo.InvariantCulture, $"&#{character.Value};"))
                : part.Bytes;
            output.Write(bytes);
        }

        return output.WrittenSpan.ToArray();
    }
}
