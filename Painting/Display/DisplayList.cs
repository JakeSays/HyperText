using System.Collections.Immutable;
using System.Numerics;
using HyperText.Painting.Recoloring;

namespace HyperText.Painting.Display;

// Everything that is visible of a document, in the order of drawing. Building it once keeps the
// order in one place.
internal sealed class DisplayList
{
    public static readonly DisplayList Empty = new([], 0, 0);

    private ImmutableArray<PaintStep> _steps;

    // The steps, in which a stored step stands for a whole list
    public ImmutableArray<PaintStep> Entries { get; }

    // The same with all steps of these lists. Large pages do not need this for the screen.
    public ImmutableArray<PaintStep> Steps
    {
        get
        {
            if (_steps.IsDefault)
            {
                _steps = CreateSteps();
            }

            return _steps;
        }
    }

    // How many shapes the painter has to draw, including those of the images in the list.
    public long ShapeCount { get; }

    // How many images are inside each other. The value is zero if the list does not contain any
    // drawing.
    public int Depth { get; }

    // The last dark version of the list, or null
    public RecoloredList? Recolored { get; set; }

    public DisplayList(ImmutableArray<PaintStep> entries, long shapeCount, int depth)
    {
        Entries = entries;
        ShapeCount = shapeCount;
        Depth = depth;
    }

    private ImmutableArray<PaintStep> CreateSteps()
    {
        var isFlat = true;
        foreach (var entry in Entries)
        {
            isFlat &= entry is not StoredStep;
        }

        if (isFlat)
        {
            return Entries;
        }

        var steps = ImmutableArray.CreateBuilder<PaintStep>();
        foreach (var entry in Entries)
        {
            if (entry is not StoredStep stored)
            {
                steps.Add(entry);
            }
            else if (stored.Translation == default)
            {
                steps.AddRange(stored.List.Steps);
            }
            else
            {
                steps.Add(SaveStep.Instance);
                steps.Add(new TransformStep(Matrix4x4.CreateTranslation(new Vector3(stored.Translation, 0))));
                steps.AddRange(stored.List.Steps);
                steps.Add(RestoreStep.Instance);
            }
        }

        return steps.DrainToImmutable();
    }
}
