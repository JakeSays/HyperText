using System;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using HyperText.Layout.Images.Avif;
using HyperText.Painting.Images;
using HyperText.Painting.Images.Avif;
using SkiaSharp;
using Xunit;

namespace HyperText.Painting.Tests.Images;

// The sample "quarters" has 32 pixels on each side: red and green above blue and white. All others
// have 16 pixels on each side.
public sealed class AvifFrameDecoderTests
{
    private const long MaximumPixelCount = 100_000;
    private const string Quarters = "rrgg rrgg bbww bbww";
    private const string Red = "rr rr";

    [Fact]
    public void PictureHasItsColors()
    {
        var file = new AvifBuilder().AddPicture("quarters.obu", 32, 32).Build();
        Assert.True(AvifFileReader.IsAvif(file));
        Assert.Equal(Quarters, Describe(file));
        var image = ImageDecoder.Decode(file, MaximumPixelCount);
        Assert.NotNull(image);
        Assert.Null(image.Animation);
    }

    [Fact]
    public void OtherFilesAreNotAvif()
    {
        Assert.False(AvifFileReader.IsAvif([]));
        Assert.False(AvifFileReader.IsAvif("GIF89a and some more text"u8));
        Assert.False(AvifFileReader.IsAvif(AvifBuilder.CreateBox("ftyp", "heic"u8.ToArray(), new byte[4], "mif1heic"u8.ToArray())));
        Assert.True(AvifFileReader.IsAvif(AvifBuilder.CreateBox("ftyp", "mif1"u8.ToArray(), new byte[4], "mif1avif"u8.ToArray())));
    }

    // The numbers are the quarter turns against the clock, and the axis for the mirror or -1.
    [Theory]
    [InlineData(1, -1, "ggww ggww rrbb rrbb")]
    [InlineData(2, -1, "wwbb wwbb ggrr ggrr")]
    [InlineData(3, -1, "bbrr bbrr wwgg wwgg")]
    [InlineData(0, 0, "bbww bbww rrgg rrgg")]
    [InlineData(0, 1, "ggrr ggrr wwbb wwbb")]
    [InlineData(1, 0, "rrbb rrbb ggww ggww")]
    [InlineData(1, 1, "wwgg wwgg bbrr bbrr")]
    public void PictureTurns(int rotation, int axis, string expected)
    {
        byte[][] properties = axis < 0
            ? [AvifBuilder.CreateRotation(rotation)]
            : [AvifBuilder.CreateRotation(rotation), AvifBuilder.CreateMirror(axis)];
        Assert.Equal(expected, Describe(new AvifBuilder().AddPicture("quarters.obu", 32, 32, properties).Build()));
    }

    // Only a part that starts at the upper left corner is visible alone. Everything else could hide
    // something from the author.
    [Theory]
    [InlineData(16, 32, -16, 0, "rr rr bb bb")]
    [InlineData(16, 32, 16, 0, Quarters)]
    [InlineData(40, 32, 8, 0, Quarters)]
    [InlineData(0, 32, 0, 0, Quarters)]
    public void PartIsVisible(int width, int height, int left, int top, string expected)
    {
        var aperture = AvifBuilder.CreateAperture(width, height, left, top);
        Assert.Equal(expected, Describe(new AvifBuilder().AddPicture("quarters.obu", 32, 32, aperture).Build()));
    }

    // The visible part comes first, and then the rotation.
    [Fact]
    public void TransformationsHaveAnOrder()
    {
        var properties = new[] { AvifBuilder.CreateRotation(1), AvifBuilder.CreateAperture(32, 16, 0, -16) };
        Assert.Equal("gg gg rr rr", Describe(new AvifBuilder().AddPicture("quarters.obu", 32, 32, properties).Build()));

        // An item that only transforms another one adds its own rotation.
        var file = new AvifBuilder()
            .Add("iden", [], AvifBuilder.CreateRotation(1))
            .AddPicture("quarters.obu", 32, 32, properties)
            .Refer("dimg", 1, 2)
            .Build();
        Assert.Equal("ggrr ggrr", Describe(file));
    }

    [Fact]
    public void ItemCannotTransformItself()
    {
        Assert.Null(Decode(new AvifBuilder().Add("iden", []).Refer("dimg", 1, 1).Build()));
        Assert.Null(Decode(new AvifBuilder().Add("iden", []).Add("iden", []).Refer("dimg", 1, 2).Refer("dimg", 2, 1).Build()));
        Assert.Null(Decode(new AvifBuilder().Add("iden", []).Build()));
    }

    // The last column of the grid is only half visible.
    [Fact]
    public void TilesAreBesideEachOther()
    {
        var file = new AvifBuilder()
            .AddGrid(2, 2, 24, 32)
            .AddPicture("red.obu", 16, 16)
            .AddPicture("blue.obu", 16, 16)
            .Refer("dimg", 1, 2, 3, 3, 2)
            .Build();
        Assert.Equal("rrb rrb bbr bbr", Describe(file));
    }

    [Theory]
    [InlineData(1, 2, 40, 16)]
    [InlineData(1, 2, 16, 16)]
    [InlineData(2, 2, 32, 32)]
    [InlineData(1, 2, 0, 16)]
    [InlineData(1, 2, 32, 5000)]
    public void GridNeedsSuitableTiles(int rowCount, int columnCount, int width, int height)
    {
        var file = new AvifBuilder()
            .AddGrid(rowCount, columnCount, width, height)
            .AddPicture("red.obu", 16, 16)
            .AddPicture("blue.obu", 16, 16)
            .Refer("dimg", 1, 2, 3)
            .Build();
        Assert.Null(Decode(file));
    }

    // The background is green, and the second picture covers the first one. A part of it is
    // outside.
    [Fact]
    public void PicturesCoverEachOther()
    {
        byte[] places = [0xFF, 0xF8, 0, 0, 0, 0, 0, 8];
        byte[] data = [0, 0, 0, 0, 0xFF, 0xFF, 0, 0, 0xFF, 0xFF, 0, 24, 0, 24, .. places];
        var file = new AvifBuilder()
            .Add("iovl", [data], AvifBuilder.CreateSize(24, 24))
            .AddPicture("red.obu", 16, 16)
            .AddPicture("blue.obu", 16, 16)
            .Refer("dimg", 1, 2, 3)
            .Build();
        Assert.Equal("rgg bbg bbg", Describe(file));
    }

    // The file contains the background as red, green and blue. A damaged file can have any number
    // for the matrix.
    [Theory]
    [InlineData(6, true)]
    [InlineData(8, true)]
    [InlineData(173, false)]
    public void BackgroundDependsOnMatrix(int matrix, bool isSupported)
    {
        byte[] data = [0, 0, 0, 0, 0xFF, 0xFF, 0, 0, 0xFF, 0xFF, 0, 24, 0, 24, 0, 0, 0, 0];
        var file = new AvifBuilder()
            .Add("iovl", [data], AvifBuilder.CreateSize(24, 24), AvifBuilder.CreateColors(1, 13, matrix, true))
            .AddPicture("red.obu", 16, 16)
            .Refer("dimg", 1, 2)
            .Build();
        using var image = Decode(file);
        Assert.Equal(isSupported, image is not null);
        if (image is not null)
        {
            using var bitmap = SKBitmap.FromImage(image);
            AssertColor(SKColors.Lime, bitmap.GetPixel(20, 20));
        }
    }

    [Fact]
    public void PictureHasTransparency()
    {
        var file = new AvifBuilder()
            .AddPicture("red.obu", 16, 16)
            .AddPicture("half.obu", 16, 16, AvifBuilder.CreateAlphaType())
            .Refer("auxl", 2, 1)
            .Build();
        AssertColor(new SKColor(0xFF, 0, 0, 0x80), file);

        // Such a picture already contains the darker colors. This one is brighter than it can be.
        var premultipliedFile = new AvifBuilder()
            .AddPicture("red.obu", 16, 16)
            .AddPicture("half.obu", 16, 16, AvifBuilder.CreateAlphaType())
            .Refer("auxl", 2, 1)
            .Refer("prem", 1, 2)
            .Build();
        AssertColor(new SKColor(0xFF, 0, 0, 0x80), premultipliedFile);

        // Only the reference connects the two pictures.
        var otherFile = new AvifBuilder()
            .AddPicture("red.obu", 16, 16)
            .AddPicture("half.obu", 16, 16, AvifBuilder.CreateAlphaType())
            .Build();
        Assert.Equal(Red, Describe(otherFile));
    }

    [Fact]
    public void TilesHaveTransparency()
    {
        var file = new AvifBuilder()
            .AddGrid(1, 2, 32, 16)
            .AddPicture("red.obu", 16, 16)
            .AddPicture("half.obu", 16, 16, AvifBuilder.CreateAlphaType())
            .Refer("dimg", 1, 2, 2)
            .Refer("auxl", 3, 2)
            .Build();
        AssertColor(new SKColor(0xFF, 0, 0, 0x80), file);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DataCanBeInParts(bool hasDataInDescription)
    {
        var sample = AvifBuilder.ReadSample("red.obu");
        var properties = new[] { AvifBuilder.CreateSize(16, 16), AvifBuilder.CreateBox("av1C", [0x81, 0, 0, 0]) };
        Assert.Equal(Red, Describe(new AvifBuilder(hasDataInDescription).Add("av01", [sample[..10], sample[10..]], properties).Build()));
    }

    // Programs choose the first picture that they can display.
    [Fact]
    public void FileHasAlternatives()
    {
        var file = new AvifBuilder()
            .AddPicture("red.obu", 16, 16)
            .AddPicture("blue.obu", 16, 16)
            .Add("hvc1", [[1, 2, 3]], AvifBuilder.CreateSize(16, 16))
            .AddAlternatives(3, 2, 1)
            .Build();
        Assert.Equal("bb bb", Describe(file));
    }

    [Fact]
    public void UnknownPropertyPreventsPicture()
    {
        Assert.Null(Decode(new AvifBuilder().AddPicture("red.obu", 16, 16, AvifBuilder.CreateBox("abcd", [])).Build()));
    }

    [Theory]
    [InlineData(17, 16)]
    [InlineData(1000, 1000)]
    [InlineData(0, 16)]
    public void SizeHasToBeSuitable(int width, int height)
    {
        Assert.Null(Decode(new AvifBuilder().AddPicture("red.obu", width, height).Build()));
    }

    // The numbers of the file are more important than those in the coded picture, which contains
    // blue, green and red here.
    [Fact]
    public void FileDescribesColors()
    {
        var file = new AvifBuilder().AddPicture("quarters.obu", 32, 32, AvifBuilder.CreateColors(1, 13, 6, true)).Build();
        Assert.Equal(Quarters, Describe(file));
        var directFile = new AvifBuilder().AddPicture("red.obu", 16, 16, AvifBuilder.CreateColors(1, 13, 0, true)).Build();
        AssertColor(new SKColor(0xFF, 0x4C, 0x55), directFile);
    }

    // Half of the largest number is much brighter if the numbers are proportional to the light.
    [Fact]
    public void ProfileChangesColors()
    {
        AssertColor(new SKColor(0x80, 0x80, 0x80), new AvifBuilder().AddPicture("half.obu", 16, 16).Build());
        var profile = AvifBuilder.CreateBox("colr", "prof"u8.ToArray(), CreateLinearProfile());
        AssertColor(new SKColor(0xBC, 0xBC, 0xBC), new AvifBuilder().AddPicture("half.obu", 16, 16, profile).Build());

        // A damaged profile does not have an effect.
        var damagedProfile = AvifBuilder.CreateBox("colr", "prof"u8.ToArray(), [1, 2, 3]);
        Assert.Equal(Quarters, Describe(new AvifBuilder().AddPicture("quarters.obu", 32, 32, damagedProfile).Build()));
        var emptyProfile = AvifBuilder.CreateBox("colr", "prof"u8.ToArray());
        Assert.Equal(Quarters, Describe(new AvifBuilder().AddPicture("quarters.obu", 32, 32, emptyProfile).Build()));
    }

    // White paper in a bright picture becomes darker, so that there is room for the light above it.
    [Fact]
    public void BrightPictureFitsOnScreen()
    {
        AssertColor(new SKColor(0xBC, 0xBC, 0xBC), new AvifBuilder().AddPicture("bright.obu", 16, 16).Build());
        var limit = AvifBuilder.CreateBox("clli", [0, 203, 0, 0]);
        AssertColor(SKColors.White, new AvifBuilder().AddPicture("bright.obu", 16, 16, limit).Build());
    }

    // The main picture is white paper, and the gain map contains the number 0.5 everywhere. The
    // channels are those of the builder.
    [Theory]
    [InlineData("0 4 1 0 0", 0xFF898989)]
    [InlineData("0 4 1 0 0 0 0 1 0 0 0 2 1 0 0", 0xFF89FFBB)]
    [InlineData("0 2 2 0 0", 0xFFA5A5A5)]
    [InlineData("0 4 1 0.25 0.125", 0xFF777777)]
    [InlineData("-1 -1 1 0 0", 0xFFFFFFFF)]
    // If the gain map is not valid, white becomes darker, so that there is room for brighter light.
    [InlineData("1 0 1 0 0", 0xFFBCBCBC)]
    [InlineData("0 4 0 0 0", 0xFFBCBCBC)]
    [InlineData("0 4 1 0", 0xFFBCBCBC)]
    public void GainMapChangesLight(string channels, uint expected)
    {
        var colors = AvifBuilder.CreateColors(1, 13, 6, true);
        AssertColor(new SKColor(expected), CreateFileWithGainMap(AvifBuilder.CreateGainMap(3, 0, false, ReadNumbers(channels)), colors));
    }

    [Fact]
    public void GainMapIsOnlyForBrightPictures()
    {
        // The variant is for brighter screens.
        var usualColor = new SKColor(0xBC, 0xBC, 0xBC);
        AssertColor(usualColor, CreateFileWithGainMap(AvifBuilder.CreateGainMap(0, 3, false, ReadNumbers("0 4 1 0 0"))));

        // The data need a newer program, or the file does not have the brand.
        var gainMap = AvifBuilder.CreateGainMap(3, 0, false, ReadNumbers("0 4 1 0 0"));
        byte[] newerGainMap = [0, 0, 1, .. gainMap[3..]];
        AssertColor(usualColor, CreateFileWithGainMap(newerGainMap));
        var file = CreateFileWithGainMap(gainMap);
        "abcd"u8.CopyTo(file.AsSpan(file.AsSpan().IndexOf("tmap"u8)));
        AssertColor(usualColor, file);
    }

    // Only red becomes darker. The result depends on what red is.
    [Fact]
    public void GainMapHasPrimaryColors()
    {
        const string Channels = "0 4 1 0 0 0 0 1 0 0 0 0 1 0 0";
        var wideColor = new SKColor(0, 0xFF, 0xFF);
        var usualColor = new SKColor(0x89, 0xFF, 0xFF);
        var colors = AvifBuilder.CreateColors(1, 13, 6, true);
        var profile = AvifBuilder.CreateBox("colr", "prof"u8.ToArray(), CreateLinearProfile());
        AssertColor(wideColor, CreateFileWithGainMap(AvifBuilder.CreateGainMap(3, 0, false, ReadNumbers(Channels))));
        AssertColor(wideColor, CreateFileWithGainMap(AvifBuilder.CreateGainMap(3, 0, true, ReadNumbers(Channels)), colors));
        AssertColor(usualColor, CreateFileWithGainMap(AvifBuilder.CreateGainMap(3, 0, false, ReadNumbers(Channels)), colors));
        AssertColor(usualColor, CreateFileWithGainMap(AvifBuilder.CreateGainMap(3, 0, false, ReadNumbers(Channels)), profile));
    }

    // The gain map has 32 pixels on each side, with other colors in each quarter.
    [Theory]
    [InlineData(1, 16)]
    [InlineData(4, 64)]
    public void GainMapHasAnySize(int tileCount, int size)
    {
        var gainMap = AvifBuilder.CreateGainMap(3, 0, false, ReadNumbers("0 2 1 0 0"));
        var colors = AvifBuilder.CreateColors(1, 13, 6, true);
        var file = new AvifBuilder()
            .AddGrid(tileCount, tileCount, size, size)
            .AddVariant(gainMap, size, size, colors)
            .AddPicture("quarters.obu", 32, 32)
            .AddPicture("bright.obu", 16, 16)
            .Refer("dimg", 1, [.. Enumerable.Repeat(4, tileCount * tileCount)])
            .Build();
        using var bitmap = SKBitmap.FromImage(Decode(file)!);
        var near = size / 4;
        var far = size - near;
        AssertColor(new SKColor(0x89, 0xFF, 0xFF), bitmap.GetPixel(near, near));
        AssertColor(new SKColor(0xFF, 0x89, 0xFF), bitmap.GetPixel(far, near));
        AssertColor(new SKColor(0xFF, 0xFF, 0x89), bitmap.GetPixel(near, far));
        AssertColor(new SKColor(0x89, 0x89, 0x89), bitmap.GetPixel(far, far));
    }

    [Fact]
    public void AnimationPlays()
    {
        var file = AvifBuilder.ReadSample("animation.avif");
        var decoder = AvifFrameDecoder.Create(file, MaximumPixelCount)!;
        string[] expected = ["rr rr", "rr rr", "gg gg", "gg gg", "bb bb", "bb bb"];
        Assert.Null(decoder.LoopCount);
        Assert.All(decoder.Durations, static duration => Assert.Equal(100, duration.TotalMilliseconds, 1.0));
        Assert.Equal(expected, Enumerable.Range(0, expected.Length).Select(index => Describe(decoder, index)));

        // The next loop, and places in any order
        int[] order = [0, 5, 2, 3, 1, 4];
        Assert.All(order, index => Assert.Equal(expected[index], Describe(decoder, index)));
        Assert.NotNull(ImageDecoder.Decode(file, MaximumPixelCount)?.Animation);
    }

    // The description of the track contains another matrix and another range than the pictures.
    [Fact]
    public void AnimationDescribesItsSamples()
    {
        var file = AvifBuilder.ReadSample("animation.avif");
        var colors = AvifBuilder.CreateColors(1, 13, 6, true);
        var place = file.AsSpan().LastIndexOf(colors);
        Assert.True(place > 0);
        AvifBuilder.CreateColors(1, 13, 9, false).CopyTo(file, place);
        Assert.Equal("rr rr", Describe(AvifFrameDecoder.Create(file, MaximumPixelCount)!, 0));
    }

    // The header of this format consists of single bits. The size is that of the picture minus 1.
    [Fact]
    public void MinimizedFileContainsPicture()
    {
        var picture = AvifBuilder.ReadSample("red.obu");
        var alpha = AvifBuilder.ReadSample("half.obu");
        var bits = "00" + "0" + "0" + "1" + "1" + "0" + "0" + "0" + "0" + "0"
            + "01" + "000" + "0" + ToBits(15, 7) + ToBits(15, 7) + "11" + "0" + "0"
            + "0" + "0"
            + ToBits(4, 3) + ToBits(picture.Length - 1, 15) + ToBits(alpha.Length, 15) + ToBits(0, 3);
        var file = CreateMinimizedFile(bits, [0x81, 0, 0x0C, 0], alpha, picture);
        Assert.True(AvifFileReader.IsAvif(file));
        AssertColor(new SKColor(0xFF, 0, 0, 0x80), file);
    }

    // The picture is gray and has 10 bits, and its brightest light is that of white paper.
    [Fact]
    public void MinimizedFileContainsBrightness()
    {
        var picture = AvifBuilder.ReadSample("bright.obu");
        var bits = "00" + "0" + "0" + "1" + "0" + "1" + "1" + "0" + "0" + "0"
            + "00" + "000" + "0" + ToBits(15, 7) + ToBits(15, 7) + "1" + ToBits(1, 3) + ToBits(9, 8) + ToBits(16, 8)
            + "0" + "100000" + ToBits(203, 16) + ToBits(0, 16)
            + "0" + "0"
            + ToBits(4, 3) + ToBits(picture.Length - 1, 15);
        AssertColor(SKColors.White, CreateMinimizedFile(bits, [0x81, 0, 0x1C, 0], picture));
    }

    // The first five bits of the third line belong to the gain map, and the variant has the usual
    // colors.
    [Fact]
    public void MinimizedFileContainsGainMap()
    {
        var picture = AvifBuilder.ReadSample("bright.obu");
        var gainPicture = AvifBuilder.ReadSample("half.obu");

        // This format leaves out the version at the start.
        var gainMap = AvifBuilder.CreateGainMap(3, 0, false, ReadNumbers("0 4 1 0 0 0 0 1 0 0 0 0 1 0 0"))[1..];
        var bits = "00" + "0" + "0" + "1" + "0" + "1" + "1" + "0" + "0" + "0"
            + "00" + "000" + "0" + ToBits(15, 7) + ToBits(15, 7) + "1" + ToBits(1, 3) + ToBits(9, 8) + ToBits(16, 8)
            + "1" + "1" + ToBits(2, 8) + "1" + "00" + "0" + "0" + "0" + "0"
            + "000000" + "000000"
            + "0" + "0" + "0"
            + ToBits(gainMap.Length, 10) + ToBits(gainPicture.Length, 15) + ToBits(0, 3) + ToBits(4, 3) + ToBits(picture.Length - 1, 15);
        AssertColor(new SKColor(0x89, 0xFF, 0xFF), CreateMinimizedFile(bits, [0x81, 0, 0x1C, 0], gainMap, gainPicture, picture));
    }

    // Neither a missing end nor wrong numbers may lead to an exception, and the decoder has to stop
    // in all cases.
    [Fact]
    public void DamagedFilesAreHarmless()
    {
        const int VariantCount = 3000;
        var random = new Random(1);
        var files = new[]
        {
            AvifBuilder.ReadSample("animation.avif"),
            new AvifBuilder()
                .AddGrid(1, 2, 32, 16)
                .AddPicture("red.obu", 16, 16)
                .AddPicture("half.obu", 16, 16, AvifBuilder.CreateAlphaType(), AvifBuilder.CreateRotation(1))
                .Refer("dimg", 1, 2, 2)
                .Refer("auxl", 3, 2)
                .AddAlternatives(1, 2)
                .Build(),
            CreateFileWithGainMap(AvifBuilder.CreateGainMap(3, 0, false, ReadNumbers("0 4 1 0 0"))),
        };
        foreach (var file in files)
        {
            for (var length = 0; length < file.Length; length++)
            {
                Decode(file[..length]);
            }

            for (var i = 0; i < VariantCount; i++)
            {
                var damagedFile = file.ToArray();
                for (var change = random.Next(1, 5); change > 0; change--)
                {
                    damagedFile[random.Next(damagedFile.Length)] = random.Next(2) == 0
                        ? (byte)random.Next(256)
                        : (byte)0xFF;
                }

                Decode(damagedFile);
            }
        }
    }

    // The main picture is white paper, and the gain map is gray.
    private static byte[] CreateFileWithGainMap(byte[] gainMap, params byte[][] properties)
    {
        return new AvifBuilder()
            .AddPicture("bright.obu", 16, 16)
            .AddVariant(gainMap, 16, 16, properties)
            .AddPicture("half.obu", 16, 16)
            .Build();
    }

    private static double[] ReadNumbers(string text)
    {
        return [.. text.Split(' ').Select(static number => double.Parse(number, CultureInfo.InvariantCulture))];
    }

    private static byte[] CreateMinimizedFile(string bits, params byte[][] parts)
    {
        const int ByteBits = 8;
        var padding = (ByteBits - (bits.Length % ByteBits)) % ByteBits;
        var header = (bits + new string('0', padding)).Chunk(ByteBits).Select(static part => Convert.ToByte(new string(part), 2)).ToArray();
        return
        [
            .. AvifBuilder.CreateBox("ftyp", "mif3avif"u8.ToArray()),
            .. AvifBuilder.CreateBox("mini", [header, .. parts]),
        ];
    }

    // Skia only creates such a profile as a part of a PNG file, where it is compressed.
    private static byte[] CreateLinearProfile()
    {
        const string Name = "iCCP";
        using var space = SKColorSpace.CreateRgb(SKColorSpaceTransferFn.Linear, SKColorSpaceXyz.Srgb);
        using var bitmap = new SKBitmap(new SKImageInfo(1, 1, SKColorType.Rgba8888, SKAlphaType.Premul, space));
        bitmap.Erase(SKColors.White);
        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        var file = data.ToArray();
        var start = file.AsSpan().IndexOf(Encoding.ASCII.GetBytes(Name)) + Name.Length;

        // The name of the profile ends with a zero, and the next byte is the method of the
        // compression.
        start += file.AsSpan(start).IndexOf((byte)0) + 2;
        using var compressedProfile = new ZLibStream(new MemoryStream(file[start..]), CompressionMode.Decompress);
        using var profile = new MemoryStream();
        compressedProfile.CopyTo(profile);
        return profile.ToArray();
    }

    private static string ToBits(int value, int count)
    {
        return Convert.ToString(value, 2).PadLeft(count, '0');
    }

    private static SKImage? Decode(byte[] file)
    {
        return AvifFileReader.IsAvif(file)
            ? AvifFrameDecoder.Create(file, MaximumPixelCount)?.Decode(0)
            : null;
    }

    private static string Describe(byte[] file)
    {
        return Describe(Decode(file)!);
    }

    private static string Describe(FrameDecoder decoder, int index)
    {
        return Describe(decoder.Decode(index)!);
    }

    // The colors in the center of all squares with 8 pixels on each side
    private static string Describe(SKImage image)
    {
        const int Step = 8;
        using var bitmap = SKBitmap.FromImage(image);
        var rows = Enumerable.Range(0, bitmap.Height / Step)
            .Select(y => string.Concat(Enumerable.Range(0, bitmap.Width / Step).Select(x => Describe(bitmap.GetPixel((x * Step) + (Step / 2), (y * Step) + (Step / 2))))));
        return string.Join(' ', rows);
    }

    private static char Describe(SKColor color)
    {
        const int Bright = 0xFC;
        const int Dark = 3;
        return color switch
        {
            { Red: >= Bright, Green: <= Dark, Blue: <= Dark } => 'r',
            { Red: <= Dark, Green: >= Bright, Blue: <= Dark } => 'g',
            { Red: <= Dark, Green: <= Dark, Blue: >= Bright } => 'b',
            { Red: >= Bright, Green: >= Bright, Blue: >= Bright } => 'w',
            _ => throw new InvalidOperationException($"The image does not contain the color {color}."),
        };
    }

    // Checks the pixel in the middle.
    private static void AssertColor(SKColor expected, byte[] file)
    {
        using var bitmap = SKBitmap.FromImage(Decode(file)!);
        AssertColor(expected, bitmap.GetPixel(bitmap.Width / 2, bitmap.Height / 2));
    }

    private static void AssertColor(SKColor expected, SKColor color)
    {
        const int Tolerance = 2;
        var difference = new[]
        {
            expected.Red - color.Red,
            expected.Green - color.Green,
            expected.Blue - color.Blue,
            expected.Alpha - color.Alpha,
        }.Max(Math.Abs);
        Assert.True(difference <= Tolerance, $"The color is {color} instead of {expected}.");
    }
}
