using System.Collections.Generic;
using System.Numerics;
using HyperText.Layout.Geometry;
using HyperText.Painting.Filters;

namespace HyperText.Painting.Display;

// Finds the area where a display list draws something. The actual area can be smaller, but never
// larger.
internal sealed class DisplayListMeasurer
{
    private readonly Stack<State> _states = new();
    private State _state = new(null);

    private DisplayListMeasurer()
    {
    }

    public static PaintRect Measure(DisplayList list)
    {
        var measurer = new DisplayListMeasurer();
        foreach (var step in list.Entries)
        {
            measurer.Add(step);
        }

        return measurer._state.Bounds;
    }

    private void Add(PaintStep step)
    {
        switch (step)
        {
            case DrawingStep drawing:
                _state.Add(drawing.Bounds);
                break;
            case StoredStep stored:
                _state.Add(stored.Bounds);
                break;
            case TransformStep transform:
                _state.Matrix = transform.Matrix * _state.Matrix;
                break;
            case ClipStep { IsInverted: false } clip:
                _state.Clip = _state.Clip.Intersect(clip.Shape.Rect.Transform(_state.Matrix));
                break;
            case LayerStep { Filter: { } filter }:
                // The lengths of the filter are in the coordinates in which the layer starts.
                _states.Push(_state);
                _state = new State(null, filter);
                break;
            case SaveStep:
            case LayerStep:
                _states.Push(_state);
                _state = new State(_state);
                break;
            case RestoreStep:
                var inner = _state;
                _state = _states.Pop();
                if (inner.Filter is { } innerFilter)
                {
                    _state.Add(innerFilter.FindBounds(inner.Bounds));
                }
                else
                {
                    _state.Bounds = inner.Bounds;
                }

                break;
            default:
                // Other shapes can only make the area smaller.
                break;
        }
    }

    private sealed class State
    {
        public PaintFilter? Filter { get; }

        public Matrix4x4 Matrix { get; set; }

        public PaintRect Clip { get; set; }

        // The area so far, in the coordinates at the start of the list or of the filter
        public PaintRect Bounds { get; set; }

        // If the outer state is null, the coordinates start again.
        public State(State? outer, PaintFilter? filter = null)
        {
            Filter = filter;
            Matrix = outer?.Matrix ?? Matrix4x4.Identity;
            Clip = outer?.Clip ?? PaintRect.Everything;
            Bounds = outer?.Bounds ?? default;
        }

        public void Add(PaintRect area)
        {
            Bounds = Bounds.Unite(area.Transform(Matrix).Intersect(Clip));
        }
    }
}
