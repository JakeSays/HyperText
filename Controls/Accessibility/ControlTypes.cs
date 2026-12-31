using System;
using Avalonia.Automation.Peers;

namespace HyperText.Controls.Accessibility;

// The types of Avalonia for the roles. Avalonia turns them into the types of each operating system,
// and some of the results are only useful on one of them. For example, "Document" becomes a simple
// text on macOS, and "Header" the head of a table on Windows.
internal static class ControlTypes
{
    public static AutomationControlType Find(ElementRole role)
    {
        return role switch
        {
            ElementRole.Document => FindForMac(AutomationControlType.Group, AutomationControlType.Document),
            ElementRole.Text => AutomationControlType.Text,
            ElementRole.Heading => FindForMac(AutomationControlType.Header, AutomationControlType.Text),
            ElementRole.Link => AutomationControlType.Hyperlink,
            ElementRole.Image => AutomationControlType.Image,
            ElementRole.List => AutomationControlType.List,
            ElementRole.ListItem => AutomationControlType.ListItem,
            ElementRole.Table => AutomationControlType.Table,
            ElementRole.Row => FindForMac(AutomationControlType.ListItem, AutomationControlType.Group),
            ElementRole.Cell => AutomationControlType.DataItem,
            ElementRole.HeaderCell => FindForMac(AutomationControlType.DataItem, AutomationControlType.HeaderItem),
            ElementRole.Quote => AutomationControlType.Group,
            ElementRole.Group => AutomationControlType.Group,
            ElementRole.Separator => AutomationControlType.Separator,
            ElementRole.Button => AutomationControlType.Button,
            ElementRole.Summary => AutomationControlType.Button,
            ElementRole.CheckBox => AutomationControlType.CheckBox,
            ElementRole.RadioButton => AutomationControlType.RadioButton,
            ElementRole.TextField => AutomationControlType.Edit,
            ElementRole.ComboBox => AutomationControlType.ComboBox,
            ElementRole.ListBox => AutomationControlType.List,
            ElementRole.Option => AutomationControlType.ListItem,
            ElementRole.Slider => AutomationControlType.Slider,
            ElementRole.SpinButton => AutomationControlType.Spinner,
            ElementRole.ProgressBar => AutomationControlType.ProgressBar,
            ElementRole.TabList => AutomationControlType.Tab,
            ElementRole.Tab => AutomationControlType.TabItem,
            _ => throw new ArgumentOutOfRangeException(nameof(role), role, "The role is not defined."),
        };
    }

    private static AutomationControlType FindForMac(AutomationControlType macType, AutomationControlType otherType)
    {
        return OperatingSystem.IsMacOS()
            ? macType
            : otherType;
    }
}
