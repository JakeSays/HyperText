namespace HyperText.Painting.Display;

// A place in a display list that is not complete yet
internal readonly struct DisplayListMark
{
    public int StepCount { get; }

    public long ShapeCount { get; }

    public int DrawingCount { get; }

    public DisplayListMark(int stepCount, long shapeCount, int drawingCount)
    {
        StepCount = stepCount;
        ShapeCount = shapeCount;
        DrawingCount = drawingCount;
    }
}
