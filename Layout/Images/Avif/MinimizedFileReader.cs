using System;
using System.Drawing;

namespace HyperText.Layout.Images.Avif;

// Reads the variant of the format for small pictures. A short header replaces the long list of
// boxes.
internal ref struct MinimizedFileReader
{
    // The numbers for the items, which this variant of the format leaves out
    private const uint PictureId = 1;
    private const uint AlphaId = 2;
    private const uint VariantId = 3;
    private const uint GainMapId = 4;

    private const int LayoutBits = 2;
    private const int CodeBits = 32;
    private const uint FirstLargeDepth = 9;
    private const uint UsualDepth = 8;

    private readonly AvifFile _result;
    private BoxReader _reader;

    // Whether the lengths of the parts have many bits
    private bool _hasLargeMetadata;
    private bool _hasLargeConfiguration;
    private bool _hasLargeData;

    private MinimizedFileReader(BoxReader reader, AvifFile result)
    {
        _reader = reader;
        _result = result;
    }

    // Adds the picture and its transparency to the file. The result is false if the header is
    // damaged.
    public static bool Read(BoxReader reader, AvifFile result)
    {
        var minimizedReader = new MinimizedFileReader(reader, result);
        minimizedReader.ReadHeader();
        return !minimizedReader._reader.IsDamaged;
    }

    private void ReadHeader()
    {
        const int VersionBits = 2;
        const int OrientationBits = 3;
        _reader.RejectIf(_reader.ReadBits(VersionBits) != 0);
        var hasTypes = _reader.ReadFlag();
        var hasFloatingPoint = _reader.ReadFlag();
        var isFullRange = _reader.ReadFlag();
        var hasAlpha = _reader.ReadFlag();
        var hasColors = _reader.ReadFlag();
        var hasBrightness = _reader.ReadFlag();
        var hasProfile = _reader.ReadFlag();
        var hasCameraData = _reader.ReadFlag();
        var hasOtherMetadata = _reader.ReadFlag();
        var layout = (PixelLayout)_reader.ReadBits(LayoutBits);
        var orientation = (PixelOrigin)(_reader.ReadBits(OrientationBits) + 1);
        var hasLargeSize = _reader.ReadFlag();
        var size = ReadSize(hasLargeSize);
        SkipSamplePlaces(layout);
        SkipDepth();
        _reader.RejectIf(hasFloatingPoint);
        var isPremultiplied = hasAlpha && _reader.ReadFlag();
        var colors = ReadColors(hasColors, hasProfile, layout, isFullRange);
        if (hasTypes)
        {
            _reader.RejectIf((FourCharacterCode)_reader.ReadBits(CodeBits) is not FourCharacterCode.CodedPicture);
            _reader.RejectIf((FourCharacterCode)_reader.ReadBits(CodeBits) is not FourCharacterCode.CodecConfiguration);
        }

        // A second picture contains the data for turning the first one into the variant for other
        // screens.
        var hasGainMap = hasBrightness && _reader.ReadFlag();
        var gainMapProperties = hasGainMap
            ? ReadGainMapFormat(size, hasLargeSize)
            : null;
        var hasVariantProfile = hasGainMap && _reader.ReadFlag();
        var variantColors = hasGainMap
            ? ReadVariantColors(hasVariantProfile)
            : null;
        var peakBrightness = hasBrightness
            ? ReadPeakBrightness()
            : 0;
        if (hasGainMap)
        {
            // How bright the variant is
            ReadPeakBrightness();
        }

        _hasLargeMetadata = (hasProfile || hasCameraData || hasOtherMetadata || hasGainMap) && _reader.ReadFlag();
        _hasLargeConfiguration = _reader.ReadFlag();
        _hasLargeData = _reader.ReadFlag();
        var profileLength = ReadProfileLength(hasProfile);
        var variantProfileLength = ReadProfileLength(hasVariantProfile);
        var gainMapMetadataLength = ReadMetadataLength(hasGainMap);
        var gainMapLength = ReadDataLength(hasGainMap);
        var gainMapConfigurationLength = ReadConfigurationLength(gainMapLength > 0);
        var configurationLength = ReadConfigurationLength(true);
        var dataLength = ReadDataLength(true) + 1;
        var alphaLength = ReadDataLength(hasAlpha);
        var alphaConfigurationLength = ReadConfigurationLength(alphaLength > 0);
        if (hasCameraData || hasOtherMetadata)
        {
            // Whether these data are compressed
            _reader.ReadFlag();
        }

        ReadMetadataLength(hasCameraData);
        ReadMetadataLength(hasOtherMetadata);
        _reader.Align();
        _reader.Skip(configurationLength + alphaConfigurationLength + gainMapConfigurationLength);
        var profile = ReadPlace(profileLength);
        var variantProfile = ReadPlace(variantProfileLength);
        var gainMapMetadata = ReadPlace(gainMapMetadataLength);
        var alphaData = ReadPlace(alphaLength);
        var gainMapData = ReadPlace(gainMapLength);
        var data = ReadPlace(dataLength);
        if (_reader.IsDamaged)
        {
            return;
        }

        _result.IsMinimized = true;
        _result.PrimaryId = PictureId;
        AddItem(PictureId, FourCharacterCode.CodedPicture, ItemProperties.Create(size, layout, colors, profile, peakBrightness, orientation), data);
        if (alphaData is { } alphaPlace)
        {
            AddItem(AlphaId, FourCharacterCode.CodedPicture, ItemProperties.CreateAlpha(size), alphaPlace);
            _result.GetItem(AlphaId).MainIds.Add(PictureId);
            if (isPremultiplied)
            {
                _result.GetItem(PictureId).PremultipliedIds.Add(AlphaId);
            }
        }

        if (gainMapProperties is not null && gainMapData is { } gainMapPlace)
        {
            AddItem(GainMapId, FourCharacterCode.CodedPicture, gainMapProperties, gainMapPlace);
            AddItem(VariantId, FourCharacterCode.ToneMap, ItemProperties.CreateVariant(size, variantColors, variantProfile), gainMapMetadata);
            _result.GetItem(VariantId).SourceIds.AddRange([PictureId, GainMapId]);
            _result.Alternatives.Add([VariantId, PictureId]);
            _result.HasToneMapBrand = true;
        }
    }

    // Goes to the end of a part. The result is null if the part is empty.
    private Range? ReadPlace(int length)
    {
        var start = _reader.Position;
        _reader.Skip(length);
        return length == 0
            ? null
            : start..(start + length);
    }

    private readonly void AddItem(uint id, FourCharacterCode type, ItemProperties properties, Range? data)
    {
        var item = _result.GetItem(id);
        item.Type = type;
        item.Properties = properties;
        if (data is { } place)
        {
            item.Data.Add(place);
        }
    }

    private Size ReadSize(bool isLarge)
    {
        const int SmallBits = 7;
        const int LargeBits = 15;
        var bits = isLarge
            ? LargeBits
            : SmallBits;
        var width = (int)_reader.ReadBits(bits) + 1;
        return new Size(width, (int)_reader.ReadBits(bits) + 1);
    }

    // The places of the color samples between the pixels. The picture itself also contains them.
    private void SkipSamplePlaces(PixelLayout layout)
    {
        if (layout is PixelLayout.HalfSize or PixelLayout.HalfWidth)
        {
            _reader.ReadFlag();
        }

        if (layout is PixelLayout.HalfSize)
        {
            _reader.ReadFlag();
        }
    }

    // The number of bits of each sample, which the picture itself also contains
    private void SkipDepth()
    {
        const int LargeDepthBits = 3;
        if (_reader.ReadFlag())
        {
            _reader.ReadBits(LargeDepthBits);
        }
    }

    private ColorDescription ReadColors(bool hasColors, bool hasProfile, PixelLayout layout, bool isFullRange)
    {
        const int NumberBits = 8;
        if (hasColors)
        {
            var primaries = (ColorPrimaries)_reader.ReadBits(NumberBits);
            var transfer = (TransferCharacteristics)_reader.ReadBits(NumberBits);
            var matrix = layout is PixelLayout.Gray
                ? MatrixCoefficients.Unspecified
                : (MatrixCoefficients)_reader.ReadBits(NumberBits);
            return new ColorDescription(primaries, transfer, matrix, isFullRange);
        }

        var usualMatrix = layout is PixelLayout.Gray
            ? MatrixCoefficients.Unspecified
            : MatrixCoefficients.Bt601;
        return hasProfile
            ? new ColorDescription(ColorPrimaries.Unspecified, TransferCharacteristics.Unspecified, usualMatrix, isFullRange)
            : new ColorDescription(ColorPrimaries.Bt709, TransferCharacteristics.Srgb, usualMatrix, isFullRange);
    }

    private ItemProperties ReadGainMapFormat(Size mainSize, bool hasLargeSize)
    {
        const int MatrixBits = 8;
        var hasMainSize = _reader.ReadFlag();
        var size = hasMainSize
            ? mainSize
            : ReadSize(hasLargeSize);
        var matrix = (MatrixCoefficients)_reader.ReadBits(MatrixBits);
        var isFullRange = _reader.ReadFlag();
        var layout = (PixelLayout)_reader.ReadBits(LayoutBits);
        SkipSamplePlaces(layout);

        // Whether the samples have a floating point
        _reader.RejectIf(_reader.ReadFlag());
        SkipDepth();
        var colors = new ColorDescription(ColorPrimaries.Unspecified, TransferCharacteristics.Unspecified, matrix, isFullRange);
        return ItemProperties.Create(size, layout, colors, null, 0, PixelOrigin.TopLeft);
    }

    // The colors of the variant that the gain map creates. The result is null if only a color
    // profile defines them.
    private ColorDescription? ReadVariantColors(bool hasProfile)
    {
        const int NumberBits = 8;
        if (_reader.ReadFlag())
        {
            var primaries = (ColorPrimaries)_reader.ReadBits(NumberBits);
            var transfer = (TransferCharacteristics)_reader.ReadBits(NumberBits);
            return new ColorDescription(primaries, transfer, (MatrixCoefficients)_reader.ReadBits(NumberBits), _reader.ReadFlag());
        }

        return hasProfile
            ? null
            : new ColorDescription(ColorPrimaries.Bt709, TransferCharacteristics.Srgb, MatrixCoefficients.Bt601, true);
    }

    // How bright the picture and the screen of the author are. The result is the brightest light in
    // the picture, or 0 if it is unknown.
    private int ReadPeakBrightness()
    {
        const int NumberBits = 32;
        const int PeakShift = 16;
        const int ScreenCount = 6;
        const int SurroundingsCount = 2;
        const int ReferenceCount = 4;
        const int WhiteCount = 1;
        var hasLimits = _reader.ReadFlag();
        var hasScreen = _reader.ReadFlag();
        var hasColorVolume = _reader.ReadFlag();
        var hasSurroundings = _reader.ReadFlag();
        var hasReference = _reader.ReadFlag();
        var hasWhite = _reader.ReadFlag();

        // The other half of the number is the average light.
        var peak = hasLimits
            ? _reader.ReadBits(NumberBits) >> PeakShift
            : 0;
        SkipNumbers(hasScreen, ScreenCount);
        if (hasColorVolume)
        {
            const int ReservedBits = 2;
            const int PrimariesCount = 6;
            _reader.ReadBits(ReservedBits);
            var hasPrimaries = _reader.ReadFlag();
            var hasMinimum = _reader.ReadFlag();
            var hasMaximum = _reader.ReadFlag();
            var hasAverage = _reader.ReadFlag();
            _reader.ReadBits(ReservedBits);
            SkipNumbers(hasPrimaries, PrimariesCount);
            SkipNumbers(hasMinimum, 1);
            SkipNumbers(hasMaximum, 1);
            SkipNumbers(hasAverage, 1);
        }

        SkipNumbers(hasSurroundings, SurroundingsCount);
        SkipNumbers(hasReference, ReferenceCount);
        SkipNumbers(hasWhite, WhiteCount);
        return (int)peak;
    }

    private void SkipNumbers(bool isPresent, int count)
    {
        const int NumberBits = 32;
        for (var i = 0; isPresent && i < count; i++)
        {
            _reader.ReadBits(NumberBits);
        }
    }

    private int ReadMetadataLength(bool isPresent)
    {
        const int SmallBits = 10;
        const int LargeBits = 20;
        var bitCount = _hasLargeMetadata
            ? LargeBits
            : SmallBits;
        return ReadLength(isPresent, bitCount);
    }

    // The file contains the length of a color profile minus one.
    private int ReadProfileLength(bool isPresent)
    {
        var length = ReadMetadataLength(isPresent);
        return isPresent
            ? length + 1
            : length;
    }

    private int ReadConfigurationLength(bool isPresent)
    {
        const int SmallBits = 3;
        const int LargeBits = 12;
        var bitCount = _hasLargeConfiguration
            ? LargeBits
            : SmallBits;
        return ReadLength(isPresent, bitCount);
    }

    private int ReadDataLength(bool isPresent)
    {
        const int SmallBits = 15;
        const int LargeBits = 28;
        var bitCount = _hasLargeData
            ? LargeBits
            : SmallBits;
        return ReadLength(isPresent, bitCount);
    }

    private int ReadLength(bool isPresent, int bits)
    {
        return isPresent
            ? (int)_reader.ReadBits(bits)
            : 0;
    }
}
