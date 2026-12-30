using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Media;
using HyperText.Dom;

namespace HyperText.TestApp.Tree;

// The tree of a message, and the computed styles of the selected element
internal sealed class DocumentTree : Grid
{
    private readonly TreeView _tree = new();
    private readonly TextBox _styles = new() { IsReadOnly = true, AcceptsReturn = true, FontFamily = FontFamily.Parse("monospace") };
    private readonly CheckBox _initialValuesBox = new() { Content = "Also show initial values" };

    public DocumentTree()
    {
        ColumnDefinitions = new ColumnDefinitions("3*,4,2*");
        _tree.ItemTemplate = new FuncTreeDataTemplate<TreeEntry>((entry, _) => new TextBlock { Text = entry?.Text }, entry => entry.Children);
        _tree.ContainerPrepared += (_, e) => OpenFirstEntries(e.Container);
        _tree.SelectionChanged += (_, _) => ShowStyles();
        _initialValuesBox.IsCheckedChanged += (_, _) => ShowStyles();
        var splitter = new GridSplitter();
        SetColumn(splitter, 1);
        DockPanel.SetDock(_initialValuesBox, Dock.Top);
        var panel = new DockPanel { Children = { _initialValuesBox, _styles } };
        SetColumn(panel, 2);
        Children.AddRange([_tree, splitter, panel]);
    }

    public void Show(Document? document)
    {
        _styles.Text = "";
        _tree.ItemsSource = document is null
            ? null
            : new List<TreeEntry> { new(document) };
    }

    private static void OpenFirstEntries(Control container)
    {
        if (container is TreeViewItem { DataContext: TreeEntry { IsInitiallyOpen: true } } item)
        {
            item.ContainerPrepared += (_, e) => OpenFirstEntries(e.Container);
            item.IsExpanded = true;
        }
    }

    // A text has the style of the element around it.
    private void ShowStyles()
    {
        var node = (_tree.SelectedItem as TreeEntry)?.Node;
        _styles.Text = (node as Element ?? node?.ParentElement) is { } element
            ? StyleDescription.Create(element, _initialValuesBox.IsChecked is true)
            : "";
    }
}
