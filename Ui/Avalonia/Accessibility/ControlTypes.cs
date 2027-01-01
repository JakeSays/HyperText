using System;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using HyperText.Ui.Common.Accessibility;

namespace HyperText.Ui.Avalonia.Accessibility;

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

    public static ToggleState Convert(CheckState state)
    {
        return state switch
        {
            CheckState.Off => ToggleState.Off,
            CheckState.On => ToggleState.On,
            CheckState.Mixed => ToggleState.Indeterminate,
            _ => throw new ArgumentOutOfRangeException(nameof(state), state, "The state is not defined."),
        };
    }

    public static AutomationLandmarkType Convert(LandmarkKind kind)
    {
        return kind switch
        {
            LandmarkKind.Banner => AutomationLandmarkType.Banner,
            LandmarkKind.Complementary => AutomationLandmarkType.Complementary,
            LandmarkKind.ContentInfo => AutomationLandmarkType.ContentInfo,
            LandmarkKind.Form => AutomationLandmarkType.Form,
            LandmarkKind.Main => AutomationLandmarkType.Main,
            LandmarkKind.Navigation => AutomationLandmarkType.Navigation,
            LandmarkKind.Region => AutomationLandmarkType.Region,
            LandmarkKind.Search => AutomationLandmarkType.Search,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The kind of the area is not defined."),
        };
    }

    // The value is null for an element that never expands.
    public static ExpandCollapseState ConvertExpansion(bool? isExpanded)
    {
        return isExpanded switch
        {
            true => ExpandCollapseState.Expanded,
            false => ExpandCollapseState.Collapsed,
            null => ExpandCollapseState.LeafNode,
        };
    }

    private static AutomationControlType FindForMac(AutomationControlType macType, AutomationControlType otherType)
    {
        return OperatingSystem.IsMacOS()
            ? macType
            : otherType;
    }
}
