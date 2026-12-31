// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Layout.Boxes;

namespace HyperText.Layout.Tables;

// Finds the column of each cell in a section. Cells of earlier rows can continue in the current
// one.
internal sealed class TableColumnTracker
{
    private readonly List<Reservation> _reservations = [];

    public int Column { get; private set; }

    public void StartRow()
    {
        Column = 0;
    }

    public void EndRow()
    {
        for (var i = _reservations.Count - 1; i >= 0; i--)
        {
            var reservation = _reservations[i].Shorten();
            if (reservation.RowCount == 0)
            {
                _reservations.RemoveAt(i);
            }
            else
            {
                _reservations[i] = reservation;
            }
        }

        _reservations.Sort(static (left, right) => left.Column.CompareTo(right.Column));
    }

    public void SkipReservedColumns()
    {
        foreach (var reservation in _reservations)
        {
            var end = reservation.Column + reservation.ColumnCount;
            if (reservation.Column <= Column && end > Column)
            {
                Column = end;
            }
        }
    }

    public void AddCell(LayoutTableCell cell)
    {
        if (cell.RowSpan > 1)
        {
            _reservations.Add(new Reservation(Column, cell.ColumnSpan, cell.RowSpan));
        }

        Column += cell.ColumnSpan;
    }

    private readonly struct Reservation
    {
        public int Column { get; }

        public int ColumnCount { get; }

        // The number of rows that are left, together with the current one
        public int RowCount { get; }

        public Reservation(int column, int columnCount, int rowCount)
        {
            Column = column;
            ColumnCount = columnCount;
            RowCount = rowCount;
        }

        public Reservation Shorten()
        {
            return new Reservation(Column, ColumnCount, RowCount - 1);
        }
    }
}
