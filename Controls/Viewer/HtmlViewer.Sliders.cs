using Avalonia.Input;
using HyperText.Layout.Forms;
using HyperText.Layout.Geometry;
using InputElement = HyperText.Dom.Elements.InputElement;

namespace HyperText.Controls.Viewer;

// Moving the button of a slider
public sealed partial class HtmlViewer
{
    // If the button is this close to a mark, it goes there, in pixels of the screen.
    private const double MarkDistance = 5;

    // The value when the user pressed the slider
    private string _sliderStart = "";

    private void PressSlider(InputElement slider, PointerEventArgs e)
    {
        _sliderStart = slider.Value;
        DragSlider(slider, e);
    }

    // As in Chrome, the middle of the button is always below the mouse.
    private void DragSlider(InputElement slider, PointerEventArgs e)
    {
        if (FindPartArea(slider, PartNames.SliderTrack) is not { } track || FindPartArea(slider, PartNames.SliderThumb) is not { } thumb)
        {
            return;
        }

        var direction = CurrentPage!.Text.FindBox(slider)!.Style.Direction;
        var place = FindPlace(e.GetPosition(this));
        LayoutUnit length;
        LayoutUnit offset;
        if (direction.IsHorizontal)
        {
            length = track.Size.Width - thumb.Size.Width;
            offset = place.Left - track.Left - (thumb.Size.Width / 2);
        }
        else
        {
            length = track.Size.Height - thumb.Size.Height;
            offset = place.Top - track.Top - (thumb.Size.Height / 2);
        }

        if (length <= LayoutUnit.Zero)
        {
            return;
        }

        var position = double.Clamp(offset.ToDouble() / length.ToDouble(), 0, 1);
        if (direction.HasReversedLines)
        {
            position = 1 - position;
        }

        UseField(() =>
        {
            if (slider.MoveSliderTo(position, MarkDistance / length.ToDouble()))
            {
                slider.ReportInputByUser();
            }
        });
    }

    private void ReleaseSlider(InputElement slider)
    {
        if (slider.Value != _sliderStart)
        {
            UseField(slider.ReportCompleteInput);
        }
    }

    private bool ProcessSliderKey(InputElement slider, Key key)
    {
        var isReversed = CurrentPage?.Text.FindBox(slider)?.Style.Direction.HasReversedLines is true;
        var sideStep = isReversed
            ? -1
            : 1;
        switch (key)
        {
            case Key.Up:
                MoveSlider(slider, 1, false);
                return true;
            case Key.Down:
                MoveSlider(slider, -1, false);
                return true;
            case Key.Right:
                MoveSlider(slider, sideStep, false);
                return true;
            case Key.Left:
                MoveSlider(slider, -sideStep, false);
                return true;
            case Key.PageUp:
                MoveSlider(slider, 1, true);
                return true;
            case Key.PageDown:
                MoveSlider(slider, -1, true);
                return true;
            case Key.Home or Key.End:
                var end = key is Key.End
                    ? 1
                    : 0;
                UseField(() =>
                {
                    if (slider.MoveSliderTo(end))
                    {
                        slider.ReportChangeByUser();
                    }
                });
                return true;
            default:
                return false;
        }
    }

    private void MoveSlider(InputElement slider, int count, bool isLarge)
    {
        UseField(() =>
        {
            if (slider.MoveSliderBySteps(count, isLarge))
            {
                slider.ReportChangeByUser();
            }
        });
    }
}
