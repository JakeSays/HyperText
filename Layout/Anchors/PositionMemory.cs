using System.Collections.Generic;
using HyperText.Css.Values;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Anchors;

// Remembers which position of a box did fit in the last frame. A box that changes its size or
// scrolls would jump back and forth between two positions otherwise.
internal sealed class PositionMemory
{
    private readonly PositionStore _store;
    private Entry _current;
    private Entry _previous;

    // Whether the box did fit into the areas of some positions in the current frame, when its
    // content had the styles for exactly these positions.
    private readonly Dictionary<int, FitTest> _tests = [];
    private int _testFrame;

    public PositionMemory(PositionStore store)
    {
        _store = store;
    }

    // The number of the position from an earlier frame, or null if there is none. It belongs to one
    // value of the property with all positions.
    public int? Find(CssValue positions)
    {
        var entry = _current.Frame < _store.Frame
            ? _current
            : _previous;
        return entry.Positions is not null && CssValue.AreEqual(entry.Positions, positions)
            ? entry.Index
            : null;
    }

    // There can be several layouts for the same frame. All of them see the entry of the frame
    // before.
    public void Add(CssValue positions, int index)
    {
        if (_current.Frame != _store.Frame)
        {
            _previous = _current;
        }

        _current = new Entry(positions, index, _store.Frame);
    }

    public void AddTest(int index, PhysicalSize areaSize, bool fits)
    {
        if (_testFrame != _store.Frame)
        {
            _tests.Clear();
            _testFrame = _store.Frame;
        }

        _tests[index] = new FitTest(areaSize, fits);
    }

    // The result is null before the first test for this position, or if its area has changed.
    public bool? FindTest(int index, PhysicalSize areaSize)
    {
        return _testFrame == _store.Frame && _tests.TryGetValue(index, out var test) && test.AreaSize == areaSize
            ? test.Fits
            : null;
    }

    private readonly struct Entry
    {
        public CssValue? Positions { get; }

        public int Index { get; }

        public int Frame { get; }

        public Entry(CssValue positions, int index, int frame)
        {
            Positions = positions;
            Index = index;
            Frame = frame;
        }
    }

    private readonly struct FitTest
    {
        public PhysicalSize AreaSize { get; }

        public bool Fits { get; }

        public FitTest(PhysicalSize areaSize, bool fits)
        {
            AreaSize = areaSize;
            Fits = fits;
        }
    }
}
