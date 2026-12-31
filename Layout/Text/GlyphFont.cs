namespace HyperText.Layout.Text;

/// <summary>A font of the glyphs on a page. An application needs its file to draw them.</summary>
/// <remarks>
/// The same font always is the same object, so an application can use it as the key of a cache. The
/// object stays valid after the layout.
/// </remarks>
public abstract class GlyphFont
{
    /// <summary>The name of the family, for example <c>Liberation Serif</c>.</summary>
    public abstract string FamilyName { get; }

    /// <summary>The weight of the letters in the file. 400 is normal, and 700 is bold.</summary>
    public abstract int Weight { get; }

    /// <summary>Whether the letters in the file are slanted.</summary>
    public abstract bool IsItalic { get; }

    /// <summary>
    /// Whether the drawing code has to make the glyphs bolder, because the family lacks a bold
    /// font. <see cref="Weight" /> is that of the file.
    /// </summary>
    public bool IsBoldSynthetic { get; }

    /// <summary>
    /// Whether the drawing code has to slant the glyphs, because the family lacks an italic font.
    /// In browsers, the top of a glyph moves to the right by a quarter of its height.
    /// </summary>
    public bool IsItalicSynthetic { get; }

    /// <summary>
    /// The number of the font in its file. It is only different from zero if the file contains
    /// several fonts.
    /// </summary>
    public abstract int FaceIndex { get; }

    internal GlyphFont(bool isBoldSynthetic, bool isItalicSynthetic)
    {
        IsBoldSynthetic = isBoldSynthetic;
        IsItalicSynthetic = isItalicSynthetic;
    }

    /// <summary>
    /// Returns the bytes of the font file in the format TrueType or OpenType. If the font is
    /// variable, the file already contains the values of the style, for example the weight.
    /// </summary>
    /// <returns>The bytes. Each call creates a new array.</returns>
    public abstract byte[] ReadFile();
}
