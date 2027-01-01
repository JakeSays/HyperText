using System;
using System.Collections.Immutable;
using System.Threading;
using System.Threading.Tasks;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Painting.Images;
using HyperText.Ui.Common.Fields;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Input;
using HyperText.Ui.Common.Menus;
using HyperText.Ui.Common.Transfer;

namespace HyperText.Ui.Common.Hosting;

// Everything that a controller needs from the toolkit. Each toolkit derives its own class for the
// control that displays the page. Unless a comment says something else, the controller only uses
// this on the thread of the control.
internal abstract class ControllerHost
{
    // The size of the control
    public abstract ViewSize Size { get; }

    // How many pixels of the screen belong to one unit of the toolkit
    public abstract double Scaling { get; }

    // The height of the content of the window, or null if the control is not in a window
    public abstract double? WindowHeight { get; }

    public abstract bool IsInWindow { get; }

    // Whether neither the control nor anything around it is hidden. It can still be outside the
    // visible part of a container.
    public abstract bool IsVisible { get; }

    // Whether the control itself has the keyboard focus
    public abstract bool IsFocused { get; }

    // Whether the control or something inside it has the keyboard focus
    public abstract bool HasFocusInside { get; }

    // The font of the application, or null if it is not installed in the system
    public abstract string? SystemFontFamily { get; }

    public abstract KeyboardShortcuts Shortcuts { get; }

    // Null until a screen reader uses the control
    public abstract IScreenReader? ScreenReader { get; }

    // The size of the content can be different now.
    public abstract void RequestLayout();

    // The content looks different now.
    public abstract void RequestDrawing();

    // Runs a necessary layout at once. This does nothing if the control is not in a window.
    public abstract void UpdateLayout();

    // Runs an action before the next picture on the screen.
    public abstract void RequestFrame(Action action);

    public abstract ControllerTimer CreateTimer(TimeSpan interval = default);

    // Runs an action later on the thread of the control. Every thread can call this.
    public abstract void Post(Action action, PostPriority priority = PostPriority.Normal);

    // Throws an exception if the current thread is not that of the control.
    public abstract void VerifyAccess();

    // The closest container that can scroll the control in a direction, or null
    public abstract ScrollArea? FindScrollArea(ScrollAxis axis);

    // Scrolls all containers until the user can see an area of the control. The result is the
    // vertical position of the closest container after this, or null if there is none.
    public abstract double? ShowArea(ViewRect area);

    // Converts a place in the window to one in the control. The result is null if the control is
    // not in a window.
    public abstract ViewPoint? ConvertFromWindow(ViewPoint point);

    public abstract void Focus(bool isByPointer);

    // Null stands for the pointer of what is around the control.
    public abstract void ShowPointer(PointerShape? shape);

    // The result is false if the toolkit cannot display images as the mouse pointer.
    public abstract bool ShowPointerImage(CursorImage image);

    // The result is null if the control cannot use the clipboard.
    public abstract Task<TransferSource?> ReadClipboard();

    public abstract Task WriteClipboard(TransferContent content);

    // Starts to drag something with the button that the user has pressed last. The result shows how
    // the other place has used the content.
    public abstract Task<TransferEffects> DragContent(TransferContent content, TransferEffects allowedEffects);

    public abstract void ShowMenu(MenuRequest menu);

    // The area is that of the field in the control.
    public abstract void OpenOptions(OptionPopup popup, ViewRect area);

    public abstract void OpenDates(DatePopup popup, ViewRect area);

    public abstract void OpenColors(ColorPopup popup, ViewRect area);

    public abstract void OpenProblem(ProblemPopup popup, ViewRect area);

    // Lets the user choose files, or a folder if the field needs one. The result is empty if the
    // user has canceled this.
    public abstract Task<ImmutableArray<HostFile>> ChooseFiles(InputElement field, FieldLabels labels, CancellationToken cancellationToken);

    // The user works with another text now.
    public abstract void AdaptInputMethod(TextInputKind kind, bool isPassword, bool hasSeveralLines);

    // The caret or the text around it has changed. The window of an input method follows it.
    public abstract void ReportCaret();
}
