using System.Collections.Immutable;
using HyperText.Dom.Events;

namespace HyperText.Dom.Elements;

// What the user does in the dialog box of a file field
public sealed partial class InputElement
{
    internal void ChooseFilesByUser(ImmutableArray<HostFile> files)
    {
        Files = files;
        WasChangedByUser = true;
        ReportChangeByUser();
    }

    // The user has closed the dialog box, and the field keeps its files.
    internal void ReportCanceledChoice()
    {
        var options = new EventOptions
        {
            Bubbles = true,
        };
        DispatchTrustedEvent(new Event("cancel", options));
    }
}
