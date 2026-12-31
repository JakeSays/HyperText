using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using HyperText.Layout.Images;
using SkiaSharp;

namespace HyperText.Painting.Images;

// Finds the frames in an animated PNG file. A mistake in the file ends the animation there, and the
// frames before it still play, as in Chrome.
internal sealed class PngAnimationReader
{
    private const int NumberSize = sizeof(uint);

    private readonly byte[] _file;
    private readonly List<PngFrame> _frames = [];
    private readonly List<Range> _sharedChunks = [];
    private Range _header;
    private SKSizeI _size;

    // The numbers of frames and loops at the start of the file. Zero loops mean that the animation
    // never ends.
    private uint _frameCount;
    private uint _loopCount;

    // The blocks of the frames have numbers, so that their order is certain.
    private uint _nextNumber;

    // Whether the picture for programs that only support single pictures has started, and whether
    // it is also the first frame.
    private bool _hasImageData;
    private bool _isImageFirstFrame;

    private PngAnimationReader(byte[] file)
    {
        _file = file;
    }

    // The result is null if the file does not contain an animation. If there is a single frame, it
    // replaces the picture for other programs.
    public static PngFrameDecoder? Read(ReadOnlySpan<byte> file, PixelOrigin origin)
    {
        if (!file.StartsWith(PngFormat.Signature) || file.IndexOf("acTL"u8) < 0)
        {
            return null;
        }

        var reader = new PngAnimationReader(file.ToArray());
        reader.ReadChunks();
        return reader.CreateDecoder(origin);
    }

    // Each block consists of the length, the type, the data and a checksum.
    private void ReadChunks()
    {
        var position = PngFormat.Signature.Length;
        var continues = true;
        while (continues && position + (2 * NumberSize) <= _file.Length)
        {
            var type = (PngChunkType)ReadNumber(position + NumberSize);
            var start = position + (2 * NumberSize);
            var end = (int)Math.Min(start + (long)ReadNumber(position), _file.Length);
            var next = Math.Min(end + NumberSize, _file.Length);
            continues = ReadChunk(type, start..end, position..next);
            position = next;
        }

        if (_frames is [.., { Data.Count: 0 }])
        {
            _frames.RemoveAt(_frames.Count - 1);
        }
    }

    private PngFrameDecoder? CreateDecoder(PixelOrigin origin)
    {
        if (_frames.Count == 0 || (_frames.Count == 1 && _isImageFirstFrame))
        {
            return null;
        }

        int? loopCount = _loopCount == 0
            ? null
            : (int)Math.Min(_loopCount, int.MaxValue);
        return new PngFrameDecoder(_file, _header, [.. _sharedChunks], [.. _frames], _size, loopCount, origin);
    }

    // The result is true if the file continues.
    private bool ReadChunk(PngChunkType type, Range data, Range chunk)
    {
        switch (type)
        {
            case PngChunkType.Header:
                return ReadHeader(data);
            case PngChunkType.AnimationControl:
                return ReadAnimation(data);
            case PngChunkType.FrameControl:
                return ReadFrame(data);
            case PngChunkType.ImageData:
                _hasImageData = true;
                if (_isImageFirstFrame && _frames.Count == 1)
                {
                    _frames[0].Data.Add(data);
                }

                return true;
            case PngChunkType.FrameData:
                return ReadFrameData(data);
            case PngChunkType.End:
                return false;
            default:
                // Everything in front of the pixels can influence their colors.
                if (!_hasImageData)
                {
                    _sharedChunks.Add(chunk);
                }

                return true;
        }
    }

    private bool ReadHeader(Range data)
    {
        const int HeaderLength = 13;
        var (start, length) = data.GetOffsetAndLength(_file.Length);
        if (length != HeaderLength)
        {
            return false;
        }

        _header = data;
        _size = new SKSizeI((int)ReadNumber(start), (int)ReadNumber(start + NumberSize));
        return _size is { Width: > 0, Height: > 0 };
    }

    private bool ReadAnimation(Range data)
    {
        var (start, length) = data.GetOffsetAndLength(_file.Length);
        if (_hasImageData || length != 2 * NumberSize)
        {
            return false;
        }

        _frameCount = ReadNumber(start);
        _loopCount = ReadNumber(start + NumberSize);
        return true;
    }

    private bool ReadFrame(Range data)
    {
        const int FrameLength = 26;
        var (start, length) = data.GetOffsetAndLength(_file.Length);
        var isComplete = _frames is not [.., { Data.Count: 0 }];
        if (!isComplete || _frames.Count >= _frameCount || length != FrameLength || ReadNumber(start) != _nextNumber)
        {
            return false;
        }

        if (CreateFrame(_file.AsSpan(start + NumberSize)) is not { } frame)
        {
            return false;
        }

        if (!_hasImageData)
        {
            // The picture for other programs always has the whole size.
            if (frame.Area.Size != _size)
            {
                return false;
            }

            _isImageFirstFrame = true;
        }

        _nextNumber++;
        _frames.Add(frame);
        return true;
    }

    private bool ReadFrameData(Range data)
    {
        var (start, length) = data.GetOffsetAndLength(_file.Length);
        var isInsideOfImage = _isImageFirstFrame && _frames.Count == 1;
        if (!_hasImageData || _frames.Count == 0 || isInsideOfImage || length < NumberSize || ReadNumber(start) != _nextNumber)
        {
            return false;
        }

        _nextNumber++;
        if (length > NumberSize)
        {
            _frames[^1].Data.Add((start + NumberSize)..(start + length));
        }

        return true;
    }

    // The result is null if one of the values is not valid.
    private PngFrame? CreateFrame(ReadOnlySpan<byte> data)
    {
        const int DurationIndex = 16;
        const int DivisorIndex = 18;
        const int DisposalIndex = 20;
        const int BlendingIndex = 21;
        const int UsualDivisor = 100;
        const byte MaximumBlending = 1;
        var width = (long)BinaryPrimitives.ReadUInt32BigEndian(data);
        var height = (long)BinaryPrimitives.ReadUInt32BigEndian(data[NumberSize..]);
        var left = (long)BinaryPrimitives.ReadUInt32BigEndian(data[(2 * NumberSize)..]);
        var top = (long)BinaryPrimitives.ReadUInt32BigEndian(data[(3 * NumberSize)..]);
        SKCodecAnimationDisposalMethod? disposal = data[DisposalIndex] switch
        {
            0 => SKCodecAnimationDisposalMethod.Keep,
            1 => SKCodecAnimationDisposalMethod.RestoreBackgroundColor,
            2 => SKCodecAnimationDisposalMethod.RestorePrevious,
            _ => null,
        };
        var isInside = width > 0 && height > 0 && left + width <= _size.Width && top + height <= _size.Height;
        if (!isInside || disposal is not { } method || data[BlendingIndex] > MaximumBlending)
        {
            return null;
        }

        var divisor = BinaryPrimitives.ReadUInt16BigEndian(data[DivisorIndex..]);
        var usedDivisor = divisor == 0
            ? UsualDivisor
            : divisor;
        var duration = TimeSpan.FromSeconds((double)BinaryPrimitives.ReadUInt16BigEndian(data[DurationIndex..]) / usedDivisor);
        var area = SKRectI.Create((int)left, (int)top, (int)width, (int)height);
        return new PngFrame(area, duration, method, data[BlendingIndex] == 0);
    }

    private uint ReadNumber(int position)
    {
        return BinaryPrimitives.ReadUInt32BigEndian(_file.AsSpan(position));
    }
}
