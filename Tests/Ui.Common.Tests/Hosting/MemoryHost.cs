using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using System.Threading.Tasks;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Painting.Images;
using HyperText.Ui.Common.Fields;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Hosting;
using HyperText.Ui.Common.Html;
using HyperText.Ui.Common.Input;
using HyperText.Ui.Common.Menus;
using HyperText.Ui.Common.Transfer;

namespace HyperText.Ui.Common.Tests.Hosting;

// A toolkit that only exists in memory. Its clock only goes on with "Advance".
internal sealed class MemoryHost : ControllerHost
{
    private const double Width = 500;
    private const double Height = 300;

    private readonly SynchronizationContext _thread = SynchronizationContext.Current!;
    private readonly List<MemoryTimer> _timers = [];
    private ViewSize _size = new(Width, Height);
    private bool _needsLayout;
    private bool _isFocused;

    // The controller of the test, or null until it exists
    public HtmlController? Controller { get; set; }

    public TimeSpan Time { get; private set; }

    public ViewSize WindowSize { get; } = new(Width, Height);

    // Null for a control that is not in a container
    public MemoryScrollArea? Scroller { get; set; }

    // Whether the toolkit can display images as the mouse pointer.
    public bool SupportsPointerImages { get; set; } = true;

    // What the mouse pointer looks like now. It is null while an image replaces it.
    public PointerShape? Pointer { get; private set; }

    public CursorImage? PointerImage { get; private set; }

    public MemorySource? Clipboard { get; set; }

    // The last content for the clipboard
    public TransferContent? CopiedContent { get; private set; }

    // The last content that the user has dragged
    public TransferContent? DraggedContent { get; private set; }

    public MenuRequest? Menu { get; private set; }

    public FieldPopup? Popup { get; private set; }

    // The area of the field for the popup, or the last one that had to become visible
    public ViewRect Area { get; private set; }

    public KeyboardShortcuts CurrentShortcuts { get; set; } = KeyboardShortcuts.CreateDefaults(false);

    public override ViewSize Size => _size;

    public override double Scaling => 1;

    public override double? WindowHeight => WindowSize.Height;

    public override bool IsInWindow => true;

    public override bool IsVisible => true;

    public override bool IsFocused => _isFocused;

    public override bool HasFocusInside => _isFocused;

    public override string? SystemFontFamily => null;

    public override KeyboardShortcuts Shortcuts => CurrentShortcuts;

    public override IScreenReader? ScreenReader => null;

    public void ChangeFocus(bool isFocused, FocusDestination destination = FocusDestination.OtherControl)
    {
        if (_isFocused == isFocused)
        {
            return;
        }

        _isFocused = isFocused;
        if (isFocused)
        {
            Controller?.ReceiveFocus(FocusReason.Other);
        }
        else
        {
            Controller?.LoseFocus(destination);
        }
    }

    // Lets the time pass. All timers tick in the right order, with a layout after each of them.
    public void Advance(TimeSpan duration)
    {
        var end = Time + duration;
        while (FindNextTimer(end) is { } timer)
        {
            Time = timer.NextTime!.Value;
            timer.Run();
            UpdateLayout();
        }

        Time = end;
    }

    public override void RequestLayout()
    {
        _needsLayout = true;
    }

    public override void RequestDrawing()
    {
    }

    public override void UpdateLayout()
    {
        const int MaximumLayoutCount = 10;
        for (var i = 0; i < MaximumLayoutCount && _needsLayout && Controller is not null; i++)
        {
            _needsLayout = false;
            var size = Controller.Measure(WindowSize.Width);
            _size = new ViewSize(Math.Max(size.Width, WindowSize.Width), Math.Max(size.Height, WindowSize.Height));
            Controller.Arrange();
            Scroller?.Arrange();
            Controller.FollowLayout();
        }
    }

    public override void RequestFrame(Action action)
    {
        _thread.Post(_ => action(), null);
    }

    public override ControllerTimer CreateTimer(TimeSpan interval = default)
    {
        var timer = new MemoryTimer(this, interval);
        _timers.Add(timer);
        return timer;
    }

    // As in Avalonia, everything except for the usual priority runs after the layout.
    public override void Post(Action action, PostPriority priority = PostPriority.Normal)
    {
        _thread.Post(Run, null);

        void Run(object? state)
        {
            if (priority is not PostPriority.Normal)
            {
                UpdateLayout();
            }

            action();
        }
    }

    public override void VerifyAccess()
    {
    }

    public override ScrollArea? FindScrollArea(ScrollAxis axis)
    {
        return Scroller;
    }

    public override double? ShowArea(ViewRect area)
    {
        Area = area;
        return Scroller?.Position.Y;
    }

    public override ViewPoint? ConvertFromWindow(ViewPoint point)
    {
        return Scroller is null
            ? point
            : Scroller.ConvertToControl(point);
    }

    public override void Focus(bool isByPointer)
    {
        ChangeFocus(true);
    }

    public override void ShowPointer(PointerShape? shape)
    {
        Pointer = shape;
        PointerImage = null;
    }

    public override bool ShowPointerImage(CursorImage image)
    {
        if (!SupportsPointerImages)
        {
            return false;
        }

        Pointer = null;
        PointerImage = image;
        return true;
    }

    public override Task<TransferSource?> ReadClipboard()
    {
        return Task.FromResult<TransferSource?>(Clipboard);
    }

    public override Task WriteClipboard(TransferContent content)
    {
        CopiedContent = content;
        return Task.CompletedTask;
    }

    public override Task<TransferEffects> DragContent(TransferContent content, TransferEffects allowedEffects)
    {
        DraggedContent = content;
        return Task.FromResult(allowedEffects & TransferEffects.Move);
    }

    public override void ShowMenu(MenuRequest menu)
    {
        Menu = menu;
    }

    public override void OpenOptions(OptionPopup popup, ViewRect area)
    {
        Open(popup, area);
    }

    public override void OpenDates(DatePopup popup, ViewRect area)
    {
        Open(popup, area);
    }

    public override void OpenColors(ColorPopup popup, ViewRect area)
    {
        Open(popup, area);
    }

    public override void OpenProblem(ProblemPopup popup, ViewRect area)
    {
        Open(popup, area);
    }

    public override Task<ImmutableArray<HostFile>> ChooseFiles(InputElement field, FieldLabels labels, CancellationToken cancellationToken)
    {
        return Task.FromResult<ImmutableArray<HostFile>>([]);
    }

    public override void AdaptInputMethod(TextInputKind kind, bool isPassword, bool hasSeveralLines)
    {
    }

    public override void ReportCaret()
    {
    }

    private void Open(FieldPopup popup, ViewRect area)
    {
        Popup = popup;
        Area = area;
        popup.Closing += (_, _) =>
        {
            if (Popup == popup)
            {
                Popup = null;
                popup.ReportClosed();
            }
        };
    }

    // The timer that ticks first, but not after the end
    private MemoryTimer? FindNextTimer(TimeSpan end)
    {
        MemoryTimer? next = null;
        foreach (var timer in _timers)
        {
            if (timer.NextTime is { } time && time <= end && !(time >= next?.NextTime))
            {
                next = timer;
            }
        }

        return next;
    }
}
