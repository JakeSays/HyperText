// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using Std.Html.Css;
using Std.Html.Layout.Boxes;

namespace Std.Html.Layout.Tables;

// The children of a table in the order of the layout: the first header is at the top, and the first footer at the bottom.
internal sealed class TableGrid
{
    private readonly LayoutTableSection? _header;
    private readonly LayoutTableSection? _footer;

    public List<LayoutBlock> Captions { get; } = [];

    public List<LayoutTableColumn> Columns { get; } = [];

    public List<LayoutTableSection> Sections { get; } = [];

    public TableGrid(LayoutTable table)
    {
        foreach (var child in table.Children)
        {
            switch (child)
            {
                case LayoutTableColumn column:
                    Columns.Add(column);
                    break;
                case LayoutTableSection section:
                    var kind = section.Style.Box.Display.Outside;
                    if (kind is CssValueKeyword.TableHeaderGroup && _header is null)
                    {
                        _header = section;
                    }
                    else if (kind is CssValueKeyword.TableFooterGroup && _footer is null)
                    {
                        _footer = section;
                    }
                    else
                    {
                        Sections.Add(section);
                    }

                    break;
                case LayoutBlock caption:
                    Captions.Add(caption);
                    break;
                default:
                    throw new InvalidOperationException("A table cannot contain this box.");
            }
        }

        if (_header is not null)
        {
            Sections.Insert(0, _header);
        }

        if (_footer is not null)
        {
            Sections.Add(_footer);
        }
    }

    // Whether the section takes part in the distribution of additional height before the header and the footer do.
    public bool IsBody(LayoutTableSection section)
    {
        return section != _header && section != _footer;
    }

    // Goes over the elements for columns. The visitor gets the first column and the number of columns of each. A group is visited
    // after the columns in it.
    public void VisitColumns(int columnCount, Action<LayoutTableColumn, int, int> visit)
    {
        var index = 0;
        foreach (var column in Columns)
        {
            if (index >= columnCount)
            {
                return;
            }

            if (!column.IsGroup || column.Children.Count == 0)
            {
                var span = Math.Min(column.Span, columnCount - index);
                visit(column, index, span);
                index += span;
                continue;
            }

            var start = index;
            foreach (var child in column.Children)
            {
                var innerColumn = (LayoutTableColumn)child;
                var span = Math.Min(innerColumn.Span, columnCount - index);
                visit(innerColumn, index, span);
                index += span;
                if (index >= columnCount)
                {
                    break;
                }
            }

            visit(column, start, index - start);
        }
    }
}
