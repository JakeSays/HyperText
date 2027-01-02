using System;
using System.Collections.Immutable;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Input.TextInput;
using Avalonia.Threading;
using Avalonia.VisualTree;
using HyperText.Dom;
using HyperText.Painting.Images;
using HyperText.Ui.Avalonia.Fields;
using HyperText.Ui.Avalonia.Html;
using HyperText.Ui.Avalonia.Transfer;
using HyperText.Ui.Common.Fields;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Hosting;
using HyperText.Ui.Common.Input;
using HyperText.Ui.Common.Menus;
using HyperText.Ui.Common.Transfer;
using InputElement = HyperText.Dom.Elements.InputElement;

namespace HyperText.Ui.Avalonia.Hosting;

// Provides the functions of Avalonia for the controller of a control.
internal sealed class ControlHost : ControllerHost
{
    private readonly HtmlControl _control;
    private readonly ImageCursors _imageCursors = new();

    // The button that the user holds. Avalonia needs this event to start dragging.
    private PointerPressedEventArgs? _press;

    internal override ViewSize Size => ToolkitConverter.Convert(_control.Bounds.Size);

    internal override double Scaling => Window?.RenderScaling ?? 1;

    internal override double? WindowHeight => Window?.ClientSize.Height;

    internal override bool IsInWindow => Window is not null;

    internal override bool IsVisible => _control.IsEffectivelyVisible;

    internal override bool IsFocused => _control.IsFocused;

    internal override bool HasFocusInside => _control.IsKeyboardFocusWithin;

    internal override string? SystemFontFamily => ApplicationFont.FamilyName;

    // The application can change the shortcuts at any time.
    internal override KeyboardShortcuts Shortcuts => _control.GetPlatformSettings()?.HotkeyConfiguration is { } configuration
        ? KeyConverter.Convert(configuration)
        : KeyboardShortcuts.CreateDefaults();

    internal override IScreenReader? ScreenReader => ControlAutomationPeer.FromElement(_control) as IScreenReader;

    private TopLevel? Window => TopLevel.GetTopLevel(_control);

    public ControlHost(HtmlControl control)
    {
        _control = control;
    }

    public void RememberPress(PointerPressedEventArgs e)
    {
        _press = e;
    }

    public void ForgetPress()
    {
        _press = null;
    }

    internal override void RequestLayout()
    {
        _control.InvalidateMeasure();
    }

    internal override void RequestDrawing()
    {
        _control.InvalidateVisual();
    }

    internal override void UpdateLayout()
    {
        _control.UpdateLayout();
    }

    internal override void RequestFrame(Action action)
    {
        Window?.RequestAnimationFrame(_ => action());
    }

    internal override ControllerTimer CreateTimer(TimeSpan interval = default)
    {
        return new DispatcherControllerTimer(interval);
    }

    internal override void Post(Action action, PostPriority priority = PostPriority.Normal)
    {
        var dispatcherPriority = priority switch
        {
            PostPriority.Normal => DispatcherPriority.Default,
            PostPriority.Loaded => DispatcherPriority.Loaded,
            PostPriority.Background => DispatcherPriority.Background,
            _ => throw new ArgumentOutOfRangeException(nameof(priority), priority, "The priority is not defined."),
        };
        Dispatcher.UIThread.Post(action, dispatcherPriority);
    }

    internal override void VerifyAccess()
    {
        _control.VerifyAccess();
    }

    internal override ScrollArea? FindScrollArea(ScrollAxis axis)
    {
        return FindScroller(axis) is { } scroller
            ? new ScrollViewerArea(_control, scroller)
            : null;
    }

    internal override double? ShowArea(ViewRect area)
    {
        var rect = ToolkitConverter.Convert(area);
        _control.BringIntoView(rect);
        var verticalScroller = FindScroller(ScrollAxis.Vertical);
        if (FindScroller(ScrollAxis.Horizontal) != verticalScroller)
        {
            // The request ends at the first container that moves, so the other one needs a request
            // of its own.
            _control.BringIntoView(rect);
        }

        return verticalScroller?.Offset.Y;
    }

    internal override ViewPoint? ConvertFromWindow(ViewPoint point)
    {
        return Window?.TranslatePoint(ToolkitConverter.Convert(point), _control) is { } result
            ? ToolkitConverter.Convert(result)
            : null;
    }

    internal override void Focus(bool isByPointer)
    {
        var method = isByPointer
            ? NavigationMethod.Pointer
            : NavigationMethod.Unspecified;
        _control.Focus(method);
    }

    internal override void ShowPointer(PointerShape? shape)
    {
        if (shape is { } usualShape)
        {
            _control.Cursor = PointerShapes.Find(usualShape);
            return;
        }

        // The mouse is outside the control, or there is nothing to point at. The system only has
        // room for a limited number of images.
        _control.Cursor = null;
        _imageCursors.Clear();
    }

    internal override bool ShowPointerImage(CursorImage image)
    {
        _control.Cursor = _imageCursors.Find(image, FindPointerScale());
        return true;
    }

    internal override async Task<TransferSource?> ReadClipboard()
    {
        return Window?.Clipboard is { } clipboard
            ? await ClipboardContent.Read(clipboard)
            : null;
    }

    internal override async Task WriteClipboard(TransferContent content)
    {
        if (Window?.Clipboard is { } clipboard)
        {
            await clipboard.SetDataAsync(TransferItems.Create(content));
        }
    }

    internal override async Task<TransferEffects> DragContent(TransferContent content, TransferEffects allowedEffects)
    {
        if (_press is not { } press)
        {
            return TransferEffects.None;
        }

        var effect = await DragDrop.DoDragDropAsync(press, TransferItems.Create(content), ToolkitConverter.Convert(allowedEffects));
        return ToolkitConverter.Convert(effect);
    }

    internal override void ShowMenu(MenuRequest menu)
    {
        _control.ShowMenu(menu);
    }

    internal override void OpenOptions(OptionPopup popup, ViewRect area)
    {
        new OptionView(popup, area.Width).Open(_control, ToolkitConverter.Convert(area));
    }

    internal override void OpenDates(DatePopup popup, ViewRect area)
    {
        new DateView(popup).Open(_control, ToolkitConverter.Convert(area));
    }

    internal override void OpenColors(ColorPopup popup, ViewRect area)
    {
        new ColorView(popup).Open(_control, ToolkitConverter.Convert(area));
    }

    internal override void OpenProblem(ProblemPopup popup, ViewRect area)
    {
        ProblemView.Open(popup, _control, ToolkitConverter.Convert(area));
    }

    internal override async Task<ImmutableArray<HostFile>> ChooseFiles(InputElement field, FieldLabels labels, CancellationToken cancellationToken)
    {
        if (Window?.StorageProvider is not { } storage)
        {
            return [];
        }

        return field.HasAttribute(HtmlAttribute.Webkitdirectory)
            ? await FilePicker.ChooseFolder(storage, labels, cancellationToken)
            : await FilePicker.ChooseFiles(storage, field, labels);
    }

    internal override void AdaptInputMethod(TextInputKind kind, bool isPassword, bool hasSeveralLines)
    {
        var contentType = kind switch
        {
            TextInputKind.Normal => TextInputContentType.Normal,
            TextInputKind.Search => TextInputContentType.Search,
            TextInputKind.Digits => TextInputContentType.Digits,
            TextInputKind.Uri => TextInputContentType.Url,
            TextInputKind.MailAddress => TextInputContentType.Email,
            TextInputKind.Password => TextInputContentType.Password,
            TextInputKind.Number => TextInputContentType.Number,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The kind of the text is not defined."),
        };
        TextInputOptions.SetContentType(_control, contentType);
        TextInputOptions.SetIsSensitive(_control, isPassword);
        TextInputOptions.SetMultiline(_control, hasSeveralLines);
        _control.InputClient.Reset();
        _control.RaiseEvent(new TextInputMethodClientRequeryRequestedEventArgs { RoutedEvent = InputMethod.TextInputMethodClientRequeryRequestedEvent });
    }

    internal override void ReportCaret()
    {
        _control.InputClient.ReportCaret();
    }

    // The closest scroll viewer that can move the control in a direction
    private ScrollViewer? FindScroller(ScrollAxis axis)
    {
        foreach (var ancestor in _control.GetVisualAncestors())
        {
            if (ancestor is ScrollViewer scroller && CanScroll(scroller, axis))
            {
                return scroller;
            }
        }

        return null;
    }

    private static bool CanScroll(ScrollViewer scroller, ScrollAxis axis)
    {
        var visibility = axis switch
        {
            ScrollAxis.Horizontal => scroller.HorizontalScrollBarVisibility,
            ScrollAxis.Vertical => scroller.VerticalScrollBarVisibility,
            _ => throw new ArgumentOutOfRangeException(nameof(axis), axis, "The direction is not defined."),
        };
        return visibility is not ScrollBarVisibility.Disabled;
    }

    // How many pixels of an image belong to one unit. Windows and X11 use the pixels of the screen.
    // All other systems enlarge the image themselves.
    private float FindPointerScale()
    {
        return Window?.TryGetPlatformHandle()?.HandleDescriptor is "HWND" or "XID"
            ? (float)Scaling
            : 1;
    }
}
