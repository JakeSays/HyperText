using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace HyperText.Painting.Tests.Images;

// Creates AVIF files with still pictures. The coded pictures come from the folder "TestData/Avif".
internal sealed class AvifBuilder
{
    private readonly List<Item> _items = [];
    private readonly List<byte[]> _references = [];
    private readonly List<byte[]> _groups = [];

    // Whether the coded pictures are a part of the description, or in a box of their own after it
    private readonly bool _hasDataInDescription;

    public AvifBuilder(bool hasDataInDescription = false)
    {
        _hasDataInDescription = hasDataInDescription;
    }

    public static byte[] ReadSample(string name)
    {
        return File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestData", "Avif", name));
    }

    // The number of the first item is 1. A browser displays this item.
    public AvifBuilder AddPicture(string sample, int width, int height, params byte[][] properties)
    {
        return Add("av01", [ReadSample(sample)], [CreateSize(width, height), CreateConfiguration(), .. properties]);
    }

    public AvifBuilder Add(string type, byte[][] data, params byte[][] properties)
    {
        _items.Add(new Item(type, data, properties));
        return this;
    }

    // Combines the items from the second one on.
    public AvifBuilder AddGrid(int rowCount, int columnCount, int width, int height, params byte[][] properties)
    {
        return Add("grid", [[0, 0, (byte)(rowCount - 1), (byte)(columnCount - 1), .. CreateNumber(width, 2), .. CreateNumber(height, 2)]], [CreateSize(width, height), .. properties]);
    }

    // The variant of the first item that a gain map creates. Programs prefer this item, whose
    // number is 2. The gain map has to be the next one.
    public AvifBuilder AddVariant(byte[] gainMap, int width, int height, params byte[][] properties)
    {
        return Add("tmap", [gainMap], [CreateSize(width, height), .. properties])
            .Refer("dimg", 2, 1, 3)
            .AddAlternatives(2, 1);
    }

    public AvifBuilder Refer(string type, int from, params int[] to)
    {
        _references.Add(CreateBox(type, [CreateNumber(from, 2), CreateNumber(to.Length, 2), .. to.Select(static id => CreateNumber(id, 2))]));
        return this;
    }

    // The items show the same picture, and the first one is the best.
    public AvifBuilder AddAlternatives(params int[] ids)
    {
        _groups.Add(CreateBox("altr", [new byte[4], CreateNumber(1, 4), CreateNumber(ids.Length, 4), .. ids.Select(static id => CreateNumber(id, 4))]));
        return this;
    }

    public byte[] Build()
    {
        // The first attempt only finds the length of the description, because the places of the
        // data depend on it.
        var descriptionLength = CreateDescription(0).Length;
        var start = CreateBox("ftyp", ["avif"u8.ToArray(), new byte[4], "avifmif1tmap"u8.ToArray()]);
        const int HeaderLength = 8;
        var data = _hasDataInDescription
            ? []
            : CreateBox("mdat", [.. _items.SelectMany(static item => item.Data)]);
        return [.. start, .. CreateDescription(start.Length + descriptionLength + HeaderLength), .. data];
    }

    public static byte[] CreateSize(int width, int height)
    {
        return CreateBox("ispe", [new byte[4], CreateNumber(width, 4), CreateNumber(height, 4)]);
    }

    // The number of quarter turns against the clock
    public static byte[] CreateRotation(int count)
    {
        return CreateBox("irot", [[(byte)count]]);
    }

    public static byte[] CreateMirror(int axis)
    {
        return CreateBox("imir", [[(byte)axis]]);
    }

    // The places are the distances between the centers, in halves of a pixel.
    public static byte[] CreateAperture(int width, int height, int horizontalPlace, int verticalPlace)
    {
        int[] numbers = [width, 1, height, 1, horizontalPlace, 2, verticalPlace, 2];
        return CreateBox("clap", [.. numbers.Select(static number => CreateNumber(number, 4))]);
    }

    public static byte[] CreateAlphaType()
    {
        return CreateBox("auxC", [new byte[4], "urn:mpeg:mpegB:cicp:systems:auxiliary:alpha\0"u8.ToArray()]);
    }

    // The first two numbers are the logarithms of the brightest light in the main picture and in
    // the variant. Each channel has the smallest and the largest logarithm of the factors, the
    // gamma, and the offsets of the main picture and of the variant.
    public static byte[] CreateGainMap(double baseBrightness, double otherBrightness, bool usesBaseColors, params double[] channels)
    {
        const int Denominator = 1000;
        const int ChannelLength = 5;
        const byte ColorFlag = 0x80;
        const byte BaseColorFlag = 0x40;
        var flags = 0;
        if (channels.Length > ChannelLength)
        {
            flags |= ColorFlag;
        }

        if (usesBaseColors)
        {
            flags |= BaseColorFlag;
        }

        double[] numbers = [baseBrightness, otherBrightness, .. channels];
        return [0, 0, 0, 0, 0, (byte)flags, .. numbers.SelectMany(static number => CreateNumber((int)(number * Denominator), 4).Concat(CreateNumber(Denominator, 4)))];
    }

    public static byte[] CreateColors(int primaries, int transfer, int matrix, bool isFullRange)
    {
        const byte LimitedRange = 0;
        const byte FullRange = 0x80;
        var range = isFullRange
            ? FullRange
            : LimitedRange;
        return CreateBox("colr", ["nclx"u8.ToArray(), CreateNumber(primaries, 2), CreateNumber(transfer, 2), CreateNumber(matrix, 2), [range]]);
    }

    public static byte[] CreateBox(string type, params byte[][] parts)
    {
        const int HeaderLength = 8;
        var content = parts.SelectMany(static part => part).ToArray();
        return [.. CreateNumber(HeaderLength + content.Length, 4), .. Encoding.ASCII.GetBytes(type), .. content];
    }

    public static byte[] CreateNumber(int value, int size)
    {
        var bytes = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(bytes, value);
        return bytes[^size..];
    }

    // Only the kind of samples matters, and the coded picture contains it again.
    private static byte[] CreateConfiguration()
    {
        return CreateBox("av1C", [[0x81, 0, 0, 0]]);
    }

    private byte[] CreateDescription(int dataStart)
    {
        var handler = CreateBox("hdlr", [new byte[8], "pict"u8.ToArray(), new byte[13]]);
        var primaryItem = CreateBox("pitm", [new byte[4], CreateNumber(1, 2)]);
        var entries = _items.Select((item, index) => CreateBox("infe", [[2, 0, 0, 0], CreateNumber(index + 1, 2), new byte[2], Encoding.ASCII.GetBytes(item.Type), new byte[1]]));
        var information = CreateBox("iinf", [new byte[4], CreateNumber(_items.Count, 2), .. entries]);
        var references = CreateBox("iref", [new byte[4], .. _references]);
        var groups = CreateBox("grpl", [.. _groups]);
        var data = _hasDataInDescription
            ? CreateBox("idat", [.. _items.SelectMany(static item => item.Data)])
            : [];
        return CreateBox("meta", [new byte[4], handler, primaryItem, information, CreateLocations(dataStart), CreateProperties(), references, groups, data]);
    }

    private byte[] CreateLocations(int dataStart)
    {
        // Offsets and lengths have four bytes. All optional numbers are missing.
        const byte Sizes = 0x44;
        var parts = new List<byte[]> { new byte[] { 1, 0, 0, 0, Sizes, 0 }, CreateNumber(_items.Count, 2) };
        var offset = dataStart;
        var constructionMethod = 0;
        if (_hasDataInDescription)
        {
            offset = 0;
            constructionMethod = 1;
        }

        for (var i = 0; i < _items.Count; i++)
        {
            parts.Add(CreateNumber(i + 1, 2));
            parts.Add(CreateNumber(constructionMethod, 2));
            parts.Add(new byte[2]);
            parts.Add(CreateNumber(_items[i].Data.Length, 2));
            foreach (var data in _items[i].Data)
            {
                parts.Add(CreateNumber(offset, 4));
                parts.Add(CreateNumber(data.Length, 4));
                offset += data.Length;
            }
        }

        return CreateBox("iloc", [.. parts]);
    }

    private byte[] CreateProperties()
    {
        const byte EssentialFlag = 0x80;
        var container = CreateBox("ipco", [.. _items.SelectMany(static item => item.Properties)]);
        var associations = new List<byte[]> { new byte[4], CreateNumber(_items.Count, 4) };
        var number = 0;
        for (var i = 0; i < _items.Count; i++)
        {
            associations.Add(CreateNumber(i + 1, 2));
            associations.Add([(byte)_items[i].Properties.Length]);
            foreach (var _ in _items[i].Properties)
            {
                number++;
                associations.Add([(byte)(number | EssentialFlag)]);
            }
        }

        return CreateBox("iprp", [container, CreateBox("ipma", [.. associations])]);
    }

    private sealed class Item
    {
        public string Type { get; }

        // Each part gets its own place in the list of the file.
        public byte[][] Data { get; }

        public byte[][] Properties { get; }

        public Item(string type, byte[][] data, byte[][] properties)
        {
            Type = type;
            Data = data;
            Properties = properties;
        }
    }
}
