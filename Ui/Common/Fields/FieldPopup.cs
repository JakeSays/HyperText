using System;

namespace HyperText.Ui.Common.Fields;

// Something that appears beside a form field. The derived classes contain its state and its rules,
// and the toolkit displays it.
internal abstract class FieldPopup
{
    // The program closes the popup, so the toolkit has to remove it from the screen.
    public event EventHandler? Closing;

    // The popup is not on the screen anymore.
    public event EventHandler? Closed;

    public void Close()
    {
        Closing?.Invoke(this, EventArgs.Empty);
    }

    // The toolkit calls this after the user or the program has closed the popup.
    public void ReportClosed()
    {
        Closed?.Invoke(this, EventArgs.Empty);
    }
}
