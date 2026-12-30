using System;
using HyperText.Editing.Commands;

namespace HyperText.Editing.Tables;

// Changes the table with the caret or with the selected cells.
internal sealed class TableCommand : ContentCommand
{
    private readonly Action<EditSession, TableSelection> _change;

    public TableCommand(Action<TableEditor> change)
    {
        _change = (session, selection) => change(new TableEditor(session, selection));
    }

    public TableCommand(Action<CellFormatter> change)
    {
        _change = (session, selection) => change(new CellFormatter(session, selection));
    }

    protected override bool CanChange(EditSession session)
    {
        return TableSelection.Find(session) is not null;
    }

    protected override void Change(EditSession session)
    {
        if (TableSelection.Find(session) is { } selection)
        {
            _change(session, selection);
        }
    }
}
