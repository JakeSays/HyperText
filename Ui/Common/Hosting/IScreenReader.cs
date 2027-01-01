using HyperText.Style;
using HyperText.Ui.Common.Geometry;

namespace HyperText.Ui.Common.Hosting;

// The objects of the toolkit that a screen reader uses to read the page
internal interface IScreenReader
{
    // The page has changed. Several changes in a row can lead to a single update.
    public void ScheduleUpdate();

    // An element has the focus in the document, so the screen reader has to announce it. The area
    // is its place in the control.
    public void MoveFocus(StyleTarget target, ViewRect area);

    // The user has left the elements.
    public void EndFocus();

    public void Speak(string text);
}
