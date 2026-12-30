namespace HyperText.Painting.Fonts.Files;

// The tables of a font file. Each number consists of the four letters of the usual name.
internal enum FontTableKind : uint
{
    // "OS/2"
    WindowsMetrics = 0x4F532F32,

    // "cmap"
    CharacterMap = 0x636D6170,

    // "head"
    Header = 0x68656164,

    // "hhea"
    HorizontalHeader = 0x68686561,

    // "hmtx"
    HorizontalMetrics = 0x686D7478,

    // "maxp"
    MaximumProfile = 0x6D617870,

    // "name"
    Names = 0x6E616D65,

    // "post"
    PostScript = 0x706F7374,

    // "glyf"
    Outlines = 0x676C7966,

    // "loca"
    OutlinePlaces = 0x6C6F6361,

    // "CFF "
    CompactOutlines = 0x43464620,

    // "CFF2"
    CompactVariableOutlines = 0x43464632,

    // "cvt "
    ControlValues = 0x63767420,

    // "fpgm"
    FontProgram = 0x6670676D,

    // "prep"
    SizeProgram = 0x70726570,

    // "gasp"
    GridFitting = 0x67617370,

    // "kern"
    Kerning = 0x6B65726E,

    // "GDEF"
    GlyphDefinitions = 0x47444546,

    // "GPOS"
    GlyphPositions = 0x47504F53,

    // "GSUB"
    GlyphSubstitutions = 0x47535542,

    // "BASE"
    Baselines = 0x42415345,

    // "MATH"
    Mathematics = 0x4D415448,

    // "vhea"
    VerticalHeader = 0x76686561,

    // "vmtx"
    VerticalMetrics = 0x766D7478,

    // "VORG"
    VerticalOrigins = 0x564F5247,

    // "fvar"
    VariationAxes = 0x66766172,

    // "avar"
    AxisMappings = 0x61766172,

    // "cvar"
    ControlValueVariations = 0x63766172,

    // "gvar"
    OutlineVariations = 0x67766172,

    // "HVAR"
    HorizontalVariations = 0x48564152,

    // "MVAR"
    MetricsVariations = 0x4D564152,

    // "VVAR"
    VerticalVariations = 0x56564152,

    // "STAT"
    StyleAttributes = 0x53544154,

    // "COLR"
    ColorLayers = 0x434F4C52,

    // "CPAL"
    ColorPalettes = 0x4350414C,

    // "CBDT"
    ColorBitmaps = 0x43424454,

    // "CBLC"
    ColorBitmapPlaces = 0x43424C43,

    // "sbix"
    StandardBitmaps = 0x73626978,
}
