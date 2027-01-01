using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;
using HyperText.Ui.Common.Fields;

namespace HyperText.Ui.Avalonia.Fields;

// Displays beside a field what is wrong with its value. A click does not close this, because the
// user may already work on the value.
internal static class ProblemView
{
    public static void Open(ProblemPopup popup, Control control, Rect area)
    {
        const double MaximumWidth = 320;
        const double Space = 8;
        var text = new TextBlock
        {
            Text = popup.Text,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = MaximumWidth,
            Margin = new Thickness(Space),
        };
        AutomationProperties.SetLiveSetting(text, AutomationLiveSetting.Assertive);
        PopupWindow.Open(popup, control, area, text, false);
    }
}
