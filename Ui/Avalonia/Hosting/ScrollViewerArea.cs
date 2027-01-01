using System;
using Avalonia;
using Avalonia.Controls;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Hosting;

namespace HyperText.Ui.Avalonia.Hosting;

// A scroll viewer around the control
internal sealed class ScrollViewerArea : ScrollArea
{
    private readonly Control _control;
    private readonly ScrollViewer _scroller;

    public override ViewVector Position => ToolkitConverter.Convert(_scroller.Offset);

    public override ViewVector MaximumPosition => ToolkitConverter.Convert(_scroller.ScrollBarMaximum);

    public override ViewSize ViewportSize => ToolkitConverter.Convert(_scroller.Viewport);

    public override ViewSize Size => ToolkitConverter.Convert(_scroller.Bounds.Size);

    public ScrollViewerArea(Control control, ScrollViewer scroller)
    {
        _control = control;
        _scroller = scroller;
    }

    // Avalonia changes the position at once.
    public override ViewVector MoveTo(ViewVector position)
    {
        _scroller.Offset = ToolkitConverter.Convert(position);
        return Position;
    }

    public override void Move(ScrollStep step)
    {
        switch (step)
        {
            case ScrollStep.LineUp:
                _scroller.LineUp();
                break;
            case ScrollStep.LineDown:
                _scroller.LineDown();
                break;
            case ScrollStep.LineLeft:
                _scroller.LineLeft();
                break;
            case ScrollStep.LineRight:
                _scroller.LineRight();
                break;
            case ScrollStep.PageUp:
                _scroller.PageUp();
                break;
            case ScrollStep.PageDown:
                _scroller.PageDown();
                break;
            case ScrollStep.Start:
                _scroller.ScrollToHome();
                break;
            case ScrollStep.End:
                _scroller.ScrollToEnd();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(step), step, "The step is not defined.");
        }
    }

    public override ViewPoint? ConvertFromControl(ViewPoint point)
    {
        return Convert(_control, _scroller, point);
    }

    public override ViewPoint? ConvertToControl(ViewPoint point)
    {
        return Convert(_scroller, _control, point);
    }

    public override ViewPoint? ConvertToContent(ViewPoint point)
    {
        return Convert(_control, _scroller.Content as Visual, point);
    }

    public override ViewPoint? ConvertFromWindow(ViewPoint point)
    {
        return Convert(TopLevel.GetTopLevel(_control), _scroller, point);
    }

    private static ViewPoint? Convert(Visual? source, Visual? target, ViewPoint point)
    {
        return source is not null && target is not null && source.TranslatePoint(ToolkitConverter.Convert(point), target) is { } result
            ? ToolkitConverter.Convert(result)
            : null;
    }
}
