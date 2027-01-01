namespace HyperText.Ui.Common.Menus;

/// <summary>
/// The words in the context menus. They are in English unless the host changes them.
/// </summary>
public sealed class MenuLabels
{
    /// <summary>Moves the selected part of the message to the clipboard.</summary>
    public string Cut { get; set; } = "Cut";

    /// <summary>Copies the selected part of the message.</summary>
    public string Copy { get; set; } = "Copy";

    /// <summary>Inserts the content of the clipboard.</summary>
    public string Paste { get; set; } = "Paste";

    /// <summary>Inserts only the text on the clipboard.</summary>
    public string PasteAsPlainText { get; set; } = "Paste as plain text";

    /// <summary>Selects the whole message.</summary>
    public string SelectAll { get; set; } = "Select all";

    /// <summary>Opens the link under the mouse.</summary>
    public string OpenLink { get; set; } = "Open link";

    /// <summary>Copies the URI of the link under the mouse.</summary>
    public string CopyLinkAddress { get; set; } = "Copy link address";

    /// <summary>Turns the link under the mouse into normal text.</summary>
    public string RemoveLink { get; set; } = "Remove link";

    /// <summary>Does not mark a word anymore in this message.</summary>
    public string IgnoreWord { get; set; } = "Ignore";

    /// <summary>Does not mark a word anymore in all messages.</summary>
    public string AddToDictionary { get; set; } = "Add to dictionary";

    /// <summary>Appears if the dictionaries do not contain any similar word.</summary>
    public string NoSuggestions { get; set; } = "No suggestions";

    /// <summary>The entry with the commands for the table under the mouse.</summary>
    public string Table { get; set; } = "Table";

    /// <summary>Adds a row above the selected cells.</summary>
    public string InsertRowAbove { get; set; } = "Insert row above";

    /// <summary>Adds a row below the selected cells.</summary>
    public string InsertRowBelow { get; set; } = "Insert row below";

    /// <summary>Adds a column before the selected cells.</summary>
    public string InsertColumnBefore { get; set; } = "Insert column before";

    /// <summary>Adds a column after the selected cells.</summary>
    public string InsertColumnAfter { get; set; } = "Insert column after";

    /// <summary>Deletes the rows with selected cells.</summary>
    public string DeleteRows { get; set; } = "Delete rows";

    /// <summary>Deletes the columns with selected cells.</summary>
    public string DeleteColumns { get; set; } = "Delete columns";

    /// <summary>Makes one cell of the selected ones.</summary>
    public string MergeCells { get; set; } = "Merge cells";

    /// <summary>Divides the selected merged cells into their rows and columns again.</summary>
    public string UnmergeCells { get; set; } = "Unmerge cells";

    /// <summary>Divides each selected cell into two cells beside each other.</summary>
    public string SplitIntoColumns { get; set; } = "Split into two columns";

    /// <summary>Divides each selected cell into two cells below each other.</summary>
    public string SplitIntoRows { get; set; } = "Split into two rows";

    /// <summary>Deletes the whole table.</summary>
    public string DeleteTable { get; set; } = "Delete table";
}
