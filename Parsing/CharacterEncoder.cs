using System;
using System.Buffers;
using System.Text;

namespace HyperText.Parsing;

// Turns text into the bytes of an old encoding, for the URIs and forms of old pages. The rules are
// those of the Encoding Standard, which are not always the opposite of decoding.
internal abstract class CharacterEncoder
{
    public static CharacterEncoder Create(CharacterEncoding encoding)
    {
        switch (encoding)
        {
            case CharacterEncoding.Ibm866:
            case CharacterEncoding.Iso88592:
            case CharacterEncoding.Iso88593:
            case CharacterEncoding.Iso88594:
            case CharacterEncoding.Iso88595:
            case CharacterEncoding.Iso88596:
            case CharacterEncoding.Iso88597:
            case CharacterEncoding.Iso88598:
            case CharacterEncoding.Iso885910:
            case CharacterEncoding.Iso885913:
            case CharacterEncoding.Iso885914:
            case CharacterEncoding.Iso885915:
            case CharacterEncoding.Iso885916:
            case CharacterEncoding.Koi8R:
            case CharacterEncoding.Koi8U:
            case CharacterEncoding.Macintosh:
            case CharacterEncoding.Windows874:
            case CharacterEncoding.Windows1250:
            case CharacterEncoding.Windows1251:
            case CharacterEncoding.Windows1252:
            case CharacterEncoding.Windows1253:
            case CharacterEncoding.Windows1254:
            case CharacterEncoding.Windows1255:
            case CharacterEncoding.Windows1256:
            case CharacterEncoding.Windows1257:
            case CharacterEncoding.Windows1258:
            case CharacterEncoding.XMacCyrillic:
                return new SingleByteEncoder(SingleByteIndexes.GetCharacters(encoding));
            case CharacterEncoding.Iso88598I:
                return new SingleByteEncoder(SingleByteIndexes.GetCharacters(CharacterEncoding.Iso88598));
            case CharacterEncoding.XUserDefined:
                return new UserDefinedEncoder();
            case CharacterEncoding.Gbk:
                return new Gb18030Encoder(true);
            case CharacterEncoding.Gb18030:
                return new Gb18030Encoder(false);
            case CharacterEncoding.Big5:
                return new Big5Encoder();
            case CharacterEncoding.EucJp:
                return new EucJpEncoder();
            case CharacterEncoding.Iso2022Jp:
                return new Iso2022JpEncoder();
            case CharacterEncoding.ShiftJis:
                return new ShiftJisEncoder();
            case CharacterEncoding.EucKr:
                return new EucKrEncoder();
            case CharacterEncoding.Utf8:
            case CharacterEncoding.Utf16BigEndian:
            case CharacterEncoding.Utf16LittleEndian:
            case CharacterEncoding.Replacement:
                throw new ArgumentException("Browsers use UTF-8 in place of this encoding.", nameof(encoding));
            default:
                throw new ArgumentOutOfRangeException(nameof(encoding), encoding, "The value is not an encoding.");
        }
    }

    public CharacterEncoder Copy()
    {
        return (CharacterEncoder)MemberwiseClone();
    }

    // The result is false if the encoding lacks the character. Then the output is ready for an
    // ASCII text in its place.
    public virtual bool Encode(Rune character, IBufferWriter<byte> output)
    {
        if (character.IsAscii)
        {
            Append(output, character.Value);
            return true;
        }

        return EncodeOther(character, output);
    }

    // Has to be called after the last character.
    public virtual void Finish(IBufferWriter<byte> output)
    {
    }

    protected abstract bool EncodeOther(Rune character, IBufferWriter<byte> output);

    protected static void Append(IBufferWriter<byte> output, params ReadOnlySpan<int> values)
    {
        var target = output.GetSpan(values.Length);
        for (var i = 0; i < values.Length; i++)
        {
            target[i] = (byte)values[i];
        }

        output.Advance(values.Length);
    }
}
