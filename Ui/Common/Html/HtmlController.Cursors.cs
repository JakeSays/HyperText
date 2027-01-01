using System.Numerics;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Painting.Images;
using HyperText.Painting.Pages;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Html;

// The shape of the mouse pointer
internal abstract partial class HtmlController
{
    // Whether the pointer can look different although the mouse has not moved, for example because
    // its image has arrived.
    private bool _isPointerOutdated;

    public bool UseCustomCursors
    {
        get;
        set
        {
            if (field != value)
            {
                ChangeLook(ref field, value);
                _isPointerOutdated = true;
            }
        }
    } = true;

    // Displays the pointer for what is under the mouse at "HoverPoint".
    private protected virtual void ShowPointer(PageHit hit, InputModifiers modifiers)
    {
        if (!ShowPointerImage(hit))
        {
            Host.ShowPointer(PageCursors.Find(hit, UseCustomCursors));
        }
    }

    // Displays the first image of the style that is available and fits into the control at this
    // place. The result is false if there is none, or if the toolkit does not support images.
    private bool ShowPointerImage(PageHit hit)
    {
        if (!UseCustomCursors || _loadedDocument is not { } loadedDocument || hit.Style.User.Cursor is not CssListValue cursors)
        {
            return false;
        }

        var visibleArea = new ViewRect(Host.Size);
        if (FindVisibleArea() is { } window)
        {
            visibleArea = visibleArea.Intersect(window);
        }

        var point = new Vector2((float)HoverPoint.X, (float)HoverPoint.Y);
        foreach (var value in cursors.Values)
        {
            if (value is not CssCursorImageValue cursor || CursorImage.Find(cursor, hit.Style, loadedDocument.Images) is not { } image)
            {
                continue;
            }

            var area = image.FindArea(point);
            if (visibleArea.Contains(new ViewRect(area.X, area.Y, area.Width, area.Height)) && Host.ShowPointerImage(image))
            {
                return true;
            }
        }

        // Only elements with boxes request their images during the layout. The shapes of a drawing
        // do this here.
        RequestFiles(loadedDocument);
        return false;
    }

    // Runs after a layout. The elements keep their states such as ":hover", because those could
    // lead to another layout.
    private void UpdatePointer()
    {
        if (!_isPointerOutdated)
        {
            return;
        }

        _isPointerOutdated = false;
        if (_mousePlace is { } place
            && Host.ConvertFromWindow(place) is { } point
            && FindHit(point) is { Scrollbar: null, Style.User.Cursor: CssListValue or CssKeywordValue { Keyword: CssValueKeyword.None } } hit)
        {
            HoverPoint = point;
            ShowPointer(hit, _mouseModifiers);
        }
    }
}
