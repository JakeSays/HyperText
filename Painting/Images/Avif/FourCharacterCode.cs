namespace HyperText.Painting.Images.Avif;

// The names in an AVIF file. Each of them consists of four letters, which are also a number. A file can contain many other names, which do
// not matter for the picture.
internal enum FourCharacterCode
{
    None = 0,

    // The start of the file with its format
    FileType = ('f' << 24) | ('t' << 16) | ('y' << 8) | 'p',

    // The brands of the format for a picture, an animation, and a small picture
    PictureBrand = ('a' << 24) | ('v' << 16) | ('i' << 8) | 'f',
    AnimationBrand = ('a' << 24) | ('v' << 16) | ('i' << 8) | 's',
    MinimizedBrand = ('m' << 24) | ('i' << 16) | ('f' << 8) | '3',

    // The other boxes on the outermost level
    Meta = ('m' << 24) | ('e' << 16) | ('t' << 8) | 'a',
    Movie = ('m' << 24) | ('o' << 16) | ('o' << 8) | 'v',
    Minimized = ('m' << 24) | ('i' << 16) | ('n' << 8) | 'i',
    CustomType = ('u' << 24) | ('u' << 16) | ('i' << 8) | 'd',

    // The boxes that describe the items of a picture
    Handler = ('h' << 24) | ('d' << 16) | ('l' << 8) | 'r',
    PrimaryItem = ('p' << 24) | ('i' << 16) | ('t' << 8) | 'm',
    ItemLocation = ('i' << 24) | ('l' << 16) | ('o' << 8) | 'c',
    ItemInformation = ('i' << 24) | ('i' << 16) | ('n' << 8) | 'f',
    ItemEntry = ('i' << 24) | ('n' << 16) | ('f' << 8) | 'e',
    ItemReferences = ('i' << 24) | ('r' << 16) | ('e' << 8) | 'f',
    ItemData = ('i' << 24) | ('d' << 16) | ('a' << 8) | 't',
    ItemProperties = ('i' << 24) | ('p' << 16) | ('r' << 8) | 'p',
    PropertyContainer = ('i' << 24) | ('p' << 16) | ('c' << 8) | 'o',
    PropertyAssociation = ('i' << 24) | ('p' << 16) | ('m' << 8) | 'a',
    Groups = ('g' << 24) | ('r' << 16) | ('p' << 8) | 'l',
    Alternatives = ('a' << 24) | ('l' << 16) | ('t' << 8) | 'r',

    // The kinds of items
    CodedPicture = ('a' << 24) | ('v' << 16) | ('0' << 8) | '1',
    Grid = ('g' << 24) | ('r' << 16) | ('i' << 8) | 'd',
    Overlay = ('i' << 24) | ('o' << 16) | ('v' << 8) | 'l',
    Identity = ('i' << 24) | ('d' << 16) | ('e' << 8) | 'n',

    // A picture with a gain map. This is also the brand of files that contain one.
    ToneMap = ('t' << 24) | ('m' << 16) | ('a' << 8) | 'p',

    // The kinds of references between items or tracks
    Auxiliary = ('a' << 24) | ('u' << 16) | ('x' << 8) | 'l',
    Derived = ('d' << 24) | ('i' << 16) | ('m' << 8) | 'g',
    Premultiplied = ('p' << 24) | ('r' << 16) | ('e' << 8) | 'm',
    Thumbnail = ('t' << 24) | ('h' << 16) | ('m' << 8) | 'b',

    // The properties
    Size = ('i' << 24) | ('s' << 16) | ('p' << 8) | 'e',
    PixelInformation = ('p' << 24) | ('i' << 16) | ('x' << 8) | 'i',
    CodecConfiguration = ('a' << 24) | ('v' << 16) | ('1' << 8) | 'C',
    Color = ('c' << 24) | ('o' << 16) | ('l' << 8) | 'r',
    ColorNumbers = ('n' << 24) | ('c' << 16) | ('l' << 8) | 'x',
    ColorProfile = ('p' << 24) | ('r' << 16) | ('o' << 8) | 'f',
    RestrictedColorProfile = ('r' << 24) | ('I' << 16) | ('C' << 8) | 'C',
    AspectRatio = ('p' << 24) | ('a' << 16) | ('s' << 8) | 'p',
    ItemAuxiliaryType = ('a' << 24) | ('u' << 16) | ('x' << 8) | 'C',
    TrackAuxiliaryType = ('a' << 24) | ('u' << 16) | ('x' << 8) | 'i',
    CleanAperture = ('c' << 24) | ('l' << 16) | ('a' << 8) | 'p',
    Rotation = ('i' << 24) | ('r' << 16) | ('o' << 8) | 't',
    Mirror = ('i' << 24) | ('m' << 16) | ('i' << 8) | 'r',
    OperatingPoint = ('a' << 24) | ('1' << 16) | ('o' << 8) | 'p',
    LayerSelector = ('l' << 24) | ('s' << 16) | ('e' << 8) | 'l',
    LayerSizes = ('a' << 24) | ('1' << 16) | ('l' << 8) | 'x',
    LightLevel = ('c' << 24) | ('l' << 16) | ('l' << 8) | 'i',

    // The boxes that describe an animation
    Track = ('t' << 24) | ('r' << 16) | ('a' << 8) | 'k',
    TrackHeader = ('t' << 24) | ('k' << 16) | ('h' << 8) | 'd',
    TrackReferences = ('t' << 24) | ('r' << 16) | ('e' << 8) | 'f',
    Edits = ('e' << 24) | ('d' << 16) | ('t' << 8) | 's',
    EditList = ('e' << 24) | ('l' << 16) | ('s' << 8) | 't',
    Media = ('m' << 24) | ('d' << 16) | ('i' << 8) | 'a',
    MediaHeader = ('m' << 24) | ('d' << 16) | ('h' << 8) | 'd',
    MediaInformation = ('m' << 24) | ('i' << 16) | ('n' << 8) | 'f',
    SampleTable = ('s' << 24) | ('t' << 16) | ('b' << 8) | 'l',
    SampleDescriptions = ('s' << 24) | ('t' << 16) | ('s' << 8) | 'd',
    SampleSizes = ('s' << 24) | ('t' << 16) | ('s' << 8) | 'z',
    SampleTimes = ('s' << 24) | ('t' << 16) | ('t' << 8) | 's',
    SamplesInChunks = ('s' << 24) | ('t' << 16) | ('s' << 8) | 'c',
    SyncSamples = ('s' << 24) | ('t' << 16) | ('s' << 8) | 's',
    ChunkOffsets = ('s' << 24) | ('t' << 16) | ('c' << 8) | 'o',
    LargeChunkOffsets = ('c' << 24) | ('o' << 16) | ('6' << 8) | '4',

    // What a track or the items contain
    PictureHandler = ('p' << 24) | ('i' << 16) | ('c' << 8) | 't',
    VideoHandler = ('v' << 24) | ('i' << 16) | ('d' << 8) | 'e',
    AuxiliaryVideoHandler = ('a' << 24) | ('u' << 16) | ('x' << 8) | 'v',
}
