using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace HyperText.Layout.Images.Avif;

// Reads the description of an animation. The tables in it contain the places of the pictures, and
// how long each of them is visible.
internal ref struct TrackReader
{
    private readonly ReadOnlySpan<byte> _file;
    private readonly FileTrack _track = new();
    private bool _isDamaged;

    // The length of the whole animation with all repetitions, and of a single run
    private ulong _trackDuration;
    private ulong _segmentDuration;
    private bool _hasEditList;
    private bool _isRepeating;

    // The places of the groups of pictures. Pictures of a group are next to each other.
    private readonly List<ulong> _chunkOffsets = [];

    // How many pictures the groups from a certain number on contain
    private readonly List<KeyValuePair<uint, uint>> _chunkSizes = [];

    // The length of each picture, or a single one for all of them
    private readonly List<uint> _sampleSizes = [];
    private uint _commonSampleSize;

    // For a number of pictures, how many units of time each of them is visible
    private readonly List<KeyValuePair<uint, uint>> _sampleTimes = [];
    private readonly HashSet<uint> _keyFrames = [];

    private TrackReader(ReadOnlySpan<byte> file)
    {
        _file = file;
    }

    // The result is null if the track is damaged.
    public static FileTrack? Read(ReadOnlySpan<byte> file, FileBox box)
    {
        var reader = new TrackReader(file);
        reader.ReadTrack(new BoxReader(file, box.Content));
        if (reader._isDamaged)
        {
            return null;
        }

        var track = reader._track;
        if (track.HasPictures)
        {
            reader.CreateSamples();
            track.LoopCount = reader.FindLoopCount();
        }

        return reader._isDamaged
            ? null
            : track;
    }

    private void ReadTrack(BoxReader reader)
    {
        while (reader.HasMore)
        {
            var box = reader.ReadBox();
            var content = reader.CreateReader(box);
            switch (box.Type)
            {
                case FourCharacterCode.TrackHeader:
                    ReadTrackHeader(content);
                    break;
                case FourCharacterCode.TrackReferences:
                    ReadReferences(content);
                    break;
                case FourCharacterCode.Edits:
                    ReadEdits(content);
                    break;
                case FourCharacterCode.Media:
                    ReadMedia(content);
                    break;
                default:
                    // The rest does not matter for the pictures.
                    break;
            }
        }

        Finish(reader);
    }

    private void ReadTrackHeader(BoxReader reader)
    {
        // The layer, the group, the volume, and a transformation that browsers ignore
        const int UnusedLength = 44;
        const int FractionSize = 16;
        var timeSize = ReadTimeSize(ref reader);
        reader.Skip(2 * timeSize);
        _track.Id = reader.ReadUInt32();
        reader.SkipReserved(sizeof(uint));
        _trackDuration = reader.ReadNumber(timeSize);
        if (timeSize == sizeof(uint) && _trackDuration == uint.MaxValue)
        {
            _trackDuration = ulong.MaxValue;
        }

        reader.SkipReserved(sizeof(ulong));
        reader.Skip(UnusedLength);
        _track.Width = (int)(reader.ReadUInt32() >> FractionSize);
        _track.Height = (int)(reader.ReadUInt32() >> FractionSize);
        Finish(reader);
    }

    // Times have 32 or 64 bits.
    private static int ReadTimeSize(ref BoxReader reader)
    {
        var version = reader.ReadVersion(out _);
        reader.RejectIf(version > 1);
        return version == 1
            ? sizeof(ulong)
            : sizeof(uint);
    }

    private void ReadReferences(BoxReader reader)
    {
        while (reader.HasMore)
        {
            var box = reader.ReadBox();
            var content = reader.CreateReader(box);
            if (box.Type is FourCharacterCode.Auxiliary)
            {
                while (content.RemainingLength >= sizeof(uint))
                {
                    _track.MainIds.Add(content.ReadUInt32());
                }
            }
            else if (box.Type is FourCharacterCode.Premultiplied)
            {
                _track.PremultipliedId = content.ReadUInt32();
            }

            Finish(content);
        }

        Finish(reader);
    }

    private void ReadEdits(BoxReader reader)
    {
        while (reader.HasMore)
        {
            var box = reader.ReadBox();
            if (box.Type is not FourCharacterCode.EditList)
            {
                continue;
            }

            var content = reader.CreateReader(box);
            var version = content.ReadVersion(out var flags);
            _hasEditList = true;
            _isRepeating = (flags & 1) != 0;
            if (_isRepeating)
            {
                content.RejectIf(version > 1 || content.ReadUInt32() != 1);
                var numberSize = version == 1
                    ? sizeof(ulong)
                    : sizeof(uint);
                _segmentDuration = content.ReadNumber(numberSize);
                content.RejectIf(_segmentDuration == 0);
            }

            Finish(content);
        }

        Finish(reader);
    }

    private void ReadMedia(BoxReader reader)
    {
        while (reader.HasMore)
        {
            var box = reader.ReadBox();
            var content = reader.CreateReader(box);
            switch (box.Type)
            {
                case FourCharacterCode.MediaHeader:
                    content.Skip(2 * ReadTimeSize(ref content));
                    _track.TimeScale = content.ReadUInt32();
                    break;
                case FourCharacterCode.Handler:
                    content.ReadFirstVersion();
                    content.SkipReserved(sizeof(uint));
                    _track.Handler = content.ReadCode();
                    break;
                case FourCharacterCode.MediaInformation:
                    ReadMediaInformation(content);
                    break;
                default:
                    // The rest does not matter for the pictures.
                    break;
            }

            Finish(content);
        }

        Finish(reader);
    }

    private void ReadMediaInformation(BoxReader reader)
    {
        while (reader.HasMore)
        {
            var box = reader.ReadBox();
            if (box.Type is FourCharacterCode.SampleTable)
            {
                ReadSampleTable(reader.CreateReader(box));
            }
        }

        Finish(reader);
    }

    private void ReadSampleTable(BoxReader reader)
    {
        while (reader.HasMore)
        {
            var box = reader.ReadBox();
            var content = reader.CreateReader(box);
            switch (box.Type)
            {
                case FourCharacterCode.SampleDescriptions:
                    ReadDescriptions(ref content);
                    break;
                case FourCharacterCode.SampleSizes:
                    ReadSampleSizes(ref content);
                    break;
                case FourCharacterCode.SampleTimes:
                    ReadPairs(ref content, _sampleTimes, 0);
                    break;
                case FourCharacterCode.SamplesInChunks:
                    // The third number chooses a description, but the first one with pictures is
                    // always good enough.
                    ReadPairs(ref content, _chunkSizes, sizeof(uint));
                    break;
                case FourCharacterCode.SyncSamples:
                    ReadKeyFrames(ref content);
                    break;
                case FourCharacterCode.ChunkOffsets:
                    ReadChunkOffsets(ref content, sizeof(uint));
                    break;
                case FourCharacterCode.LargeChunkOffsets:
                    ReadChunkOffsets(ref content, sizeof(ulong));
                    break;
                default:
                    // The rest does not matter for the pictures.
                    break;
            }

            Finish(content);
        }

        Finish(reader);
    }

    private void ReadDescriptions(ref BoxReader reader)
    {
        // Sizes, resolutions and the program of the author, which readers should ignore
        const int UnusedLength = 78;
        reader.ReadVersion(out _);
        reader.ReadUInt32();
        while (reader.HasMore)
        {
            var box = reader.ReadBox();
            if (box.Type is not FourCharacterCode.CodedPicture || _track.HasPictures)
            {
                continue;
            }

            var content = reader.CreateReader(box);
            content.Skip(UnusedLength);
            while (content.HasMore)
            {
                var property = content.ReadBox();
                if (ItemProperties.IsKnown(property.Type))
                {
                    content.RejectIf(!_track.Properties.Add(property.Type, content.CreateReader(property)));
                }
            }

            Finish(content);
            _track.HasPictures = _track.Properties.Layout is not null;
        }
    }

    private void ReadSampleSizes(ref BoxReader reader)
    {
        reader.ReadFirstVersion();
        _commonSampleSize = reader.ReadUInt32();
        var count = reader.ReadUInt32();
        for (var i = 0U; _commonSampleSize == 0 && i < count && !reader.IsDamaged; i++)
        {
            _sampleSizes.Add(reader.ReadUInt32());
        }
    }

    // Reads a table with two numbers in each line that matter to us.
    private static void ReadPairs(ref BoxReader reader, List<KeyValuePair<uint, uint>> pairs, int unusedLength)
    {
        reader.ReadFirstVersion();
        var count = reader.ReadUInt32();
        for (var i = 0U; i < count && !reader.IsDamaged; i++)
        {
            pairs.Add(new KeyValuePair<uint, uint>(reader.ReadUInt32(), reader.ReadUInt32()));
            reader.Skip(unusedLength);
        }
    }

    private readonly void ReadKeyFrames(ref BoxReader reader)
    {
        reader.ReadFirstVersion();
        var count = reader.ReadUInt32();
        for (var i = 0U; i < count && !reader.IsDamaged; i++)
        {
            _keyFrames.Add(reader.ReadUInt32());
        }
    }

    private readonly void ReadChunkOffsets(ref BoxReader reader, int size)
    {
        reader.ReadFirstVersion();
        var count = reader.ReadUInt32();
        for (var i = 0U; i < count && !reader.IsDamaged; i++)
        {
            _chunkOffsets.Add(reader.ReadNumber(size));
        }
    }

    // Combines the tables. Each picture needs at least one byte of the file, so that a small file
    // cannot contain billions of them.
    private void CreateSamples()
    {
        var samples = ImmutableArray.CreateBuilder<PictureSample>();
        var durations = ImmutableArray.CreateBuilder<TimeSpan>();
        var sizeIndex = -1;
        var timeIndex = 0;
        var timeCount = 0U;
        for (var chunk = 0; chunk < _chunkOffsets.Count; chunk++)
        {
            while (sizeIndex + 1 < _chunkSizes.Count && _chunkSizes[sizeIndex + 1].Key <= chunk + 1)
            {
                sizeIndex++;
            }

            var offset = _chunkOffsets[chunk];
            var count = sizeIndex < 0
                ? 0
                : _chunkSizes[sizeIndex].Value;
            for (var i = 0U; i < count; i++)
            {
                if (FindSampleSize(samples.Count) is not { } size || offset + size > (ulong)_file.Length)
                {
                    _isDamaged = true;
                    return;
                }

                var number = (uint)samples.Count + 1;
                var place = (int)offset..(int)(offset + size);
                samples.Add(new PictureSample([place], number == 1 || _keyFrames.Contains(number)));
                offset += size;
                while (timeIndex + 1 < _sampleTimes.Count && timeCount >= _sampleTimes[timeIndex].Key)
                {
                    timeIndex++;
                    timeCount = 0;
                }

                timeCount++;
                durations.Add(CreateDuration(timeIndex));
            }
        }

        _track.Samples = samples.ToImmutable();
        _track.Durations = durations.ToImmutable();
    }

    private readonly uint? FindSampleSize(int index)
    {
        if (_commonSampleSize > 0)
        {
            return _commonSampleSize;
        }

        return index < _sampleSizes.Count && _sampleSizes[index] > 0
            ? _sampleSizes[index]
            : null;
    }

    private readonly TimeSpan CreateDuration(int index)
    {
        // Longer than anybody waits
        const double LongestDuration = 1_000_000;
        if (index >= _sampleTimes.Count || _track.TimeScale == 0)
        {
            return TimeSpan.Zero;
        }

        var seconds = _sampleTimes[index].Value / (double)_track.TimeScale;
        return TimeSpan.FromSeconds(Math.Min(seconds, LongestDuration));
    }

    // The number of repetitions follows from the length of the track. Older files do not contain
    // this, and play forever.
    private readonly int? FindLoopCount()
    {
        if (!_hasEditList || (_isRepeating && _trackDuration == ulong.MaxValue))
        {
            return null;
        }

        if (!_isRepeating || _trackDuration == 0)
        {
            return 1;
        }

        var count = ((_trackDuration - 1) / _segmentDuration) + 1;
        return count > int.MaxValue
            ? null
            : (int)count;
    }

    private void Finish(BoxReader reader)
    {
        _isDamaged = _isDamaged || reader.IsDamaged;
    }
}
