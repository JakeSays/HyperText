using System.Collections.Generic;
using Avalonia.Controls;
using HyperText.Editing.Commands;
using HyperText.Ui.Avalonia.Editor;
using Color = System.Drawing.Color;

namespace HyperText.TestApp.Editor;

// Inserts a table, or changes the one with the caret.
internal sealed class TableForm : FlyoutForm
{
    private const double MaximumRowCount = 200;
    private const double MaximumColumnCount = 50;
    private const int UsualRowCount = 3;
    private const int UsualColumnCount = 3;

    private readonly HtmlEditor _editor;
    private readonly NumericUpDown _rowCount;
    private readonly NumericUpDown _columnCount;

    // The buttons that need a table
    private readonly List<Button> _tableButtons = [];

    public TableForm(HtmlEditor editor)
    {
        _editor = editor;
        _rowCount = CreateNumber("Rows", MaximumRowCount);
        _rowCount.Value = UsualRowCount;
        _columnCount = CreateNumber("Columns", MaximumColumnCount);
        _columnCount.Value = UsualColumnCount;
        AddRow(_rowCount, _columnCount, CreateButton("Insert table", Insert));
        AddRow(CreateTableButton("Row above", EditCommands.InsertRowAbove), CreateTableButton("Row below", EditCommands.InsertRowBelow));
        AddRow(CreateTableButton("Column before", EditCommands.InsertColumnBefore), CreateTableButton("Column after", EditCommands.InsertColumnAfter));
        AddRow(
            CreateTableButton("Delete rows", EditCommands.DeleteRows),
            CreateTableButton("Delete columns", EditCommands.DeleteColumns),
            CreateTableButton("Delete table", EditCommands.DeleteTable));
        AddRow(
            CreateTableButton("Lines around cells", EditCommands.SetCellBorder(Color.Gray)),
            CreateTableButton("Remove these lines", EditCommands.SetCellBorder(null)));
        AddRow(
            CreateTableButton("Lines everywhere", EditCommands.SetTableBorder(Color.Gray)),
            CreateTableButton("Remove all lines", EditCommands.SetTableBorder(null)));
        AddRow(
            CreateTableButton("Yellow", EditCommands.SetCellBackground(Color.LightYellow)),
            CreateTableButton("Blue", EditCommands.SetCellBackground(Color.AliceBlue)),
            CreateTableButton("Gray", EditCommands.SetCellBackground(Color.WhiteSmoke)),
            CreateTableButton("No color", EditCommands.SetCellBackground(null)));
    }

    protected override void Update()
    {
        var hasTable = _editor.State?.Table is not null;
        foreach (var button in _tableButtons)
        {
            button.IsEnabled = hasTable;
        }
    }

    private Button CreateTableButton(string label, EditCommand command)
    {
        var button = CreateButton(label, () => Run(command));
        _tableButtons.Add(button);
        return button;
    }

    private void Insert()
    {
        Run(EditCommands.InsertTable((int)(_rowCount.Value ?? UsualRowCount), (int)(_columnCount.Value ?? UsualColumnCount)));
    }

    private void Run(EditCommand command)
    {
        Hide();
        _editor.Execute(command);
        _editor.Focus();
    }
}
