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

/// <summary>
/// The connection between a controller and the control that displays the page. Each toolkit has its
/// own class for this, and an application only passes the object on.
/// </summary>
/// <remarks>
/// An application cannot derive its own class, because the contract changes with the controllers.
/// </remarks>
public abstract class ControllerHost
{
    // Unless a comment says something else, the controller only uses this object on the thread of
    // the control.
    internal ControllerHost()
    {
    }

    // The size of the control
    internal abstract ViewSize Size { get; }

    // How many pixels of the screen belong to one unit of the toolkit
    internal abstract double Scaling { get; }

    // The height of the content of the window, or null if the control is not in a window
    internal abstract double? WindowHeight { get; }

    internal abstract bool IsInWindow { get; }

    // Whether neither the control nor anything around it is hidden. It can still be outside the
    // visible part of a container.
    internal abstract bool IsVisible { get; }

    // Whether the control itself has the keyboard focus
    internal abstract bool IsFocused { get; }

    // Whether the control or something inside it has the keyboard focus
    internal abstract bool HasFocusInside { get; }

    // The font of the application, or null if it is not installed in the system
    internal abstract string? SystemFontFamily { get; }

    internal abstract KeyboardShortcuts Shortcuts { get; }

    // Null until a screen reader uses the control
    internal abstract IScreenReader? ScreenReader { get; }

    // The size of the content can be different now.
    internal abstract void RequestLayout();

    // The content looks different now.
    internal abstract void RequestDrawing();

    // Runs a necessary layout at once. This does nothing if the control is not in a window.
    internal abstract void UpdateLayout();

    // Runs an action before the next picture on the screen.
    internal abstract void RequestFrame(Action action);

    internal abstract ControllerTimer CreateTimer(TimeSpan interval = default);

    // Runs an action later on the thread of the control. Every thread can call this.
    internal abstract void Post(Action action, PostPriority priority = PostPriority.Normal);

    // Throws an exception if the current thread is not that of the control.
    internal abstract void VerifyAccess();

    // The closest container that can scroll the control in a direction, or null
    internal abstract ScrollArea? FindScrollArea(ScrollAxis axis);

    // Scrolls all containers until the user can see an area of the control. The result is the
    // vertical position of the closest container after this, or null if there is none.
    internal abstract double? ShowArea(ViewRect area);

    // Converts a place in the window to one in the control. The result is null if the control is
    // not in a window.
    internal abstract ViewPoint? ConvertFromWindow(ViewPoint point);

    internal abstract void Focus(bool isByPointer);

    // Null stands for the pointer of what is around the control.
    internal abstract void ShowPointer(PointerShape? shape);

    // The result is false if the toolkit cannot display images as the mouse pointer.
    internal abstract bool ShowPointerImage(CursorImage image);

    // The result is null if the control cannot use the clipboard.
    internal abstract Task<TransferSource?> ReadClipboard();

    internal abstract Task WriteClipboard(TransferContent content);

    // Starts to drag something with the button that the user has pressed last. The result shows how
    // the other place has used the content.
    internal abstract Task<TransferEffects> DragContent(TransferContent content, TransferEffects allowedEffects);

    internal abstract void ShowMenu(MenuRequest menu);

    // The area is that of the field in the control.
    internal abstract void OpenOptions(OptionPopup popup, ViewRect area);

    internal abstract void OpenDates(DatePopup popup, ViewRect area);

    internal abstract void OpenColors(ColorPopup popup, ViewRect area);

    internal abstract void OpenProblem(ProblemPopup popup, ViewRect area);

    // Lets the user choose files, or a folder if the field needs one. The result is empty if the
    // user has canceled this.
    internal abstract Task<ImmutableArray<HostFile>> ChooseFiles(InputElement field, FieldLabels labels, CancellationToken cancellationToken);

    // The user works with another text now.
    internal abstract void AdaptInputMethod(TextInputKind kind, bool isPassword, bool hasSeveralLines);

    // The caret or the text around it has changed. The window of an input method follows it.
    internal abstract void ReportCaret();
}
