using HyperText.Dom.Elements;
using HyperText.Layout.Forms;
using HyperText.Layout.Geometry;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Viewer;

// Moving the button of a slider
internal sealed partial class ViewerController
{
    // If the button is this close to a mark, it goes there, in pixels of the screen.
    private const double MarkDistance = 5;

    // The value when the user pressed the slider
    private string _sliderStart = "";

    private void PressSlider(InputElement slider, PointerInput pointer)
    {
        _sliderStart = slider.Value;
        DragSlider(slider, pointer);
    }

    // As in Chrome, the middle of the button is always below the mouse.
    private void DragSlider(InputElement slider, PointerInput pointer)
    {
        if (FindPartArea(slider, PartNames.SliderTrack) is not { } track || FindPartArea(slider, PartNames.SliderThumb) is not { } thumb)
        {
            return;
        }

        var direction = CurrentPage!.Text.FindBox(slider)!.Style.Direction;
        var place = FindPlace(pointer.Position);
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

    private bool ProcessSliderKey(InputElement slider, InputKey key)
    {
        var isReversed = CurrentPage?.Text.FindBox(slider)?.Style.Direction.HasReversedLines is true;
        var sideStep = isReversed
            ? -1
            : 1;
        switch (key)
        {
            case InputKey.Up:
                MoveSlider(slider, 1, false);
                return true;
            case InputKey.Down:
                MoveSlider(slider, -1, false);
                return true;
            case InputKey.Right:
                MoveSlider(slider, sideStep, false);
                return true;
            case InputKey.Left:
                MoveSlider(slider, -sideStep, false);
                return true;
            case InputKey.PageUp:
                MoveSlider(slider, 1, true);
                return true;
            case InputKey.PageDown:
                MoveSlider(slider, -1, true);
                return true;
            case InputKey.Home or InputKey.End:
                var end = key is InputKey.End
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
