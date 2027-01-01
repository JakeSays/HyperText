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

    public override ViewSize Size => ToolkitConverter.Convert(_control.Bounds.Size);

    public override double Scaling => Window?.RenderScaling ?? 1;

    public override double? WindowHeight => Window?.ClientSize.Height;

    public override bool IsInWindow => Window is not null;

    public override bool IsVisible => _control.IsEffectivelyVisible;

    public override bool IsFocused => _control.IsFocused;

    public override bool HasFocusInside => _control.IsKeyboardFocusWithin;

    public override string? SystemFontFamily => ApplicationFont.FamilyName;

    // The application can change the shortcuts at any time.
    public override KeyboardShortcuts Shortcuts => _control.GetPlatformSettings()?.HotkeyConfiguration is { } configuration
        ? ToolkitConverter.Convert(configuration)
        : KeyboardShortcuts.CreateDefaults();

    public override IScreenReader? ScreenReader => ControlAutomationPeer.FromElement(_control) as IScreenReader;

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

    public override void RequestLayout()
    {
        _control.InvalidateMeasure();
    }

    public override void RequestDrawing()
    {
        _control.InvalidateVisual();
    }

    public override void UpdateLayout()
    {
        _control.UpdateLayout();
    }

    public override void RequestFrame(Action action)
    {
        Window?.RequestAnimationFrame(_ => action());
    }

    public override ControllerTimer CreateTimer(TimeSpan interval = default)
    {
        return new DispatcherControllerTimer(interval);
    }

    public override void Post(Action action, PostPriority priority = PostPriority.Normal)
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

    public override void VerifyAccess()
    {
        _control.VerifyAccess();
    }

    public override ScrollArea? FindScrollArea(ScrollAxis axis)
    {
        return FindScroller(axis) is { } scroller
            ? new ScrollViewerArea(_control, scroller)
            : null;
    }

    public override double? ShowArea(ViewRect area)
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

    public override ViewPoint? ConvertFromWindow(ViewPoint point)
    {
        return Window?.TranslatePoint(ToolkitConverter.Convert(point), _control) is { } result
            ? ToolkitConverter.Convert(result)
            : null;
    }

    public override void Focus(bool isByPointer)
    {
        var method = isByPointer
            ? NavigationMethod.Pointer
            : NavigationMethod.Unspecified;
        _control.Focus(method);
    }

    public override void ShowPointer(PointerShape? shape)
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

    public override bool ShowPointerImage(CursorImage image)
    {
        _control.Cursor = _imageCursors.Find(image, FindPointerScale());
        return true;
    }

    public override async Task<TransferSource?> ReadClipboard()
    {
        return Window?.Clipboard is { } clipboard
            ? await ClipboardContent.Read(clipboard)
            : null;
    }

    public override async Task WriteClipboard(TransferContent content)
    {
        if (Window?.Clipboard is { } clipboard)
        {
            await clipboard.SetDataAsync(TransferItems.Create(content));
        }
    }

    public override async Task<TransferEffects> DragContent(TransferContent content, TransferEffects allowedEffects)
    {
        if (_press is not { } press)
        {
            return TransferEffects.None;
        }

        var effect = await DragDrop.DoDragDropAsync(press, TransferItems.Create(content), ToolkitConverter.Convert(allowedEffects));
        return ToolkitConverter.Convert(effect);
    }

    public override void ShowMenu(MenuRequest menu)
    {
        _control.ShowMenu(menu);
    }

    public override void OpenOptions(OptionPopup popup, ViewRect area)
    {
        new OptionView(popup, area.Width).Open(_control, ToolkitConverter.Convert(area));
    }

    public override void OpenDates(DatePopup popup, ViewRect area)
    {
        new DateView(popup).Open(_control, ToolkitConverter.Convert(area));
    }

    public override void OpenColors(ColorPopup popup, ViewRect area)
    {
        new ColorView(popup).Open(_control, ToolkitConverter.Convert(area));
    }

    public override void OpenProblem(ProblemPopup popup, ViewRect area)
    {
        ProblemView.Open(popup, _control, ToolkitConverter.Convert(area));
    }

    public override async Task<ImmutableArray<HostFile>> ChooseFiles(InputElement field, FieldLabels labels, CancellationToken cancellationToken)
    {
        if (Window?.StorageProvider is not { } storage)
        {
            return [];
        }

        return field.HasAttribute(HtmlAttribute.Webkitdirectory)
            ? await FilePicker.ChooseFolder(storage, labels, cancellationToken)
            : await FilePicker.ChooseFiles(storage, field, labels);
    }

    public override void AdaptInputMethod(TextInputKind kind, bool isPassword, bool hasSeveralLines)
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

    public override void ReportCaret()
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
