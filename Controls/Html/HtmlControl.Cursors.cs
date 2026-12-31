using System.Numerics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using HyperText.Controls.Email;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Painting.Images;
using HyperText.Painting.Pages;

namespace HyperText.Controls.Html;

// The shape of the mouse pointer
public abstract partial class HtmlControl
{
    /// <summary>Defines the property <see cref="UseCustomCursors" />.</summary>
    public static readonly StyledProperty<bool> UseCustomCursorsProperty =
        AvaloniaProperty.Register<HtmlControl, bool>(nameof(UseCustomCursors), true);

    private readonly ImageCursors _imageCursors = new();

    // Whether the pointer can look different although the mouse has not moved, for example because
    // its image has arrived.
    private bool _isCursorOutdated;

    /// <summary>
    /// Whether the CSS property <c>cursor</c> can replace the mouse pointer by an image, or hide it
    /// with <c>none</c>. Otherwise, the pointer always has one of the shapes of the operating
    /// system. The default is true, but false in an <see cref="EmailEditor" />.
    /// </summary>
    /// <remarks>
    /// An image can look like a pointer at another place, so an application should set this to
    /// false for content from strangers, such as email. As in browsers, an image only appears if it
    /// has at most 128 × 128 CSS pixels, and if it is completely inside of the visible part of the
    /// control. Its file comes from the <see cref="ResourceProvider" />.
    /// </remarks>
    public bool UseCustomCursors
    {
        get => GetValue(UseCustomCursorsProperty);
        set => SetValue(UseCustomCursorsProperty, value);
    }

    // The pointer for what is under the mouse at "HoverPoint"
    private protected virtual Cursor? FindCursor(PageHit hit, KeyModifiers modifiers)
    {
        return FindImageCursor(hit) ?? PageCursors.Find(hit, UseCustomCursors);
    }

    // The first image of the style that is available and fits into the control at this place, or
    // null
    private Cursor? FindImageCursor(PageHit hit)
    {
        if (!UseCustomCursors || _loadedDocument is not { } loadedDocument || hit.Style.User.Cursor is not CssListValue cursors)
        {
            return null;
        }

        var visibleArea = new Rect(Bounds.Size);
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
            if (visibleArea.Contains(new Rect(area.X, area.Y, area.Width, area.Height)))
            {
                return _imageCursors.Find(image, FindCursorScale());
            }
        }

        // Only elements with boxes request their images during the layout. The shapes of a drawing
        // do this here.
        RequestFiles(loadedDocument);
        return null;
    }

    // How many pixels of an image belong to one unit. Windows and X11 use the pixels of the screen.
    // All other systems enlarge the image themselves.
    private float FindCursorScale()
    {
        return TopLevel.GetTopLevel(this)?.TryGetPlatformHandle()?.HandleDescriptor is "HWND" or "XID"
            ? (float)GetScaling()
            : 1;
    }

    // Runs after a layout. The elements keep their states such as ":hover", because those could
    // lead to another layout.
    private void UpdateCursor()
    {
        if (!_isCursorOutdated)
        {
            return;
        }

        _isCursorOutdated = false;
        if (_mousePlace is { } place
            && TopLevel.GetTopLevel(this)?.TranslatePoint(place, this) is { } point
            && FindHit(point) is { Scrollbar: null, Style.User.Cursor: CssListValue or CssKeywordValue { Keyword: CssValueKeyword.None } } hit)
        {
            HoverPoint = point;
            Cursor = FindCursor(hit, _mouseModifiers);
        }
    }

    private void ClearCursors()
    {
        Cursor = null;
        _imageCursors.Clear();
    }
}
