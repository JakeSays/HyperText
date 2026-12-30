/*
 * Copyright (C) 2010 Google, Inc. All Rights Reserved.
 * Copyright (C) 2011, 2014 Apple Inc. All rights reserved.
 *
 * Redistribution and use in source and binary forms, with or without
 * modification, are permitted provided that the following conditions
 * are met:
 * 1. Redistributions of source code must retain the above copyright
 *    notice, this list of conditions and the following disclaimer.
 * 2. Redistributions in binary form must reproduce the above copyright
 *    notice, this list of conditions and the following disclaimer in the
 *    documentation and/or other materials provided with the distribution.
 *
 * THIS SOFTWARE IS PROVIDED BY GOOGLE INC. ``AS IS'' AND ANY
 * EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE
 * IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR
 * PURPOSE ARE DISCLAIMED.  IN NO EVENT SHALL GOOGLE INC. OR
 * CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL,
 * EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT LIMITED TO,
 * PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE, DATA, OR
 * PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY
 * OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT
 * (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
 * OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
 */
// Modifications Copyright (c) Jake Helfert.

using System.Diagnostics;
using System.Text;
using HyperText.Dom;

namespace HyperText.Parsing;

// The table modes: InTable, InCaption, InColumnGroup, InTableBody, InRow and InCell. They insert missing <tbody> and
// <tr> elements, and move content that is not in a cell in front of the table.
internal sealed partial class HtmlTreeBuilder
{
    private static readonly TagActions<TableStartTagAction> TableStartTagActions = new TagActions<TableStartTagAction>()
        .Add(TableStartTagAction.Caption, HtmlTag.Caption)
        .Add(TableStartTagAction.ColumnGroup, HtmlTag.Colgroup)
        .Add(TableStartTagAction.Column, HtmlTag.Col)
        .Add(TableStartTagAction.Section, HtmlTag.Tbody, HtmlTag.Tfoot, HtmlTag.Thead)
        .Add(TableStartTagAction.CellOrRow, HtmlTag.Td, HtmlTag.Th, HtmlTag.Tr)
        .Add(TableStartTagAction.Table, HtmlTag.Table)
        .Add(TableStartTagAction.HeadContent, HtmlTag.Style, HtmlTag.Script, HtmlTag.Template)
        .Add(TableStartTagAction.Input, HtmlTag.Input)
        .Add(TableStartTagAction.Form, HtmlTag.Form);

    private static readonly TagActions<ColumnGroupStartTagAction> ColumnGroupStartTagActions = new TagActions<ColumnGroupStartTagAction>()
        .Add(ColumnGroupStartTagAction.Html, HtmlTag.Html)
        .Add(ColumnGroupStartTagAction.Column, HtmlTag.Col)
        .Add(ColumnGroupStartTagAction.Template, HtmlTag.Template);

    private static readonly TagActions<TableBodyStartTagAction> TableBodyStartTagActions = new TagActions<TableBodyStartTagAction>()
        .Add(TableBodyStartTagAction.Row, HtmlTag.Tr)
        .Add(TableBodyStartTagAction.Cell, HtmlTag.Td, HtmlTag.Th)
        .Add(
            TableBodyStartTagAction.TablePart,
            HtmlTag.Caption,
            HtmlTag.Col,
            HtmlTag.Colgroup,
            HtmlTag.Tbody,
            HtmlTag.Tfoot,
            HtmlTag.Thead);

    private static readonly TagActions<RowStartTagAction> RowStartTagActions = new TagActions<RowStartTagAction>()
        .Add(RowStartTagAction.Cell, HtmlTag.Td, HtmlTag.Th)
        .Add(
            RowStartTagAction.RowOrTablePart,
            HtmlTag.Tr,
            HtmlTag.Caption,
            HtmlTag.Col,
            HtmlTag.Colgroup,
            HtmlTag.Tbody,
            HtmlTag.Tfoot,
            HtmlTag.Thead);

    private static readonly TagActions<TableEndTagAction> TableEndTagActions = new TagActions<TableEndTagAction>()
        .Add(TableEndTagAction.Table, HtmlTag.Table)
        .Add(
            TableEndTagAction.Ignored,
            HtmlTag.Body,
            HtmlTag.Caption,
            HtmlTag.Col,
            HtmlTag.Colgroup,
            HtmlTag.Html,
            HtmlTag.Tbody,
            HtmlTag.Tfoot,
            HtmlTag.Thead,
            HtmlTag.Td,
            HtmlTag.Th,
            HtmlTag.Tr);

    private static readonly TagActions<CaptionEndTagAction> CaptionEndTagActions = new TagActions<CaptionEndTagAction>()
        .Add(CaptionEndTagAction.Caption, HtmlTag.Caption)
        .Add(CaptionEndTagAction.Table, HtmlTag.Table)
        .Add(
            CaptionEndTagAction.Ignored,
            HtmlTag.Body,
            HtmlTag.Col,
            HtmlTag.Colgroup,
            HtmlTag.Html,
            HtmlTag.Tbody,
            HtmlTag.Tfoot,
            HtmlTag.Thead,
            HtmlTag.Td,
            HtmlTag.Th,
            HtmlTag.Tr);

    private static readonly TagActions<ColumnGroupEndTagAction> ColumnGroupEndTagActions = new TagActions<ColumnGroupEndTagAction>()
        .Add(ColumnGroupEndTagAction.ColumnGroup, HtmlTag.Colgroup)
        .Add(ColumnGroupEndTagAction.Ignored, HtmlTag.Col)
        .Add(ColumnGroupEndTagAction.Template, HtmlTag.Template);

    private static readonly TagActions<TableBodyEndTagAction> TableBodyEndTagActions = new TagActions<TableBodyEndTagAction>()
        .Add(TableBodyEndTagAction.Section, HtmlTag.Tbody, HtmlTag.Tfoot, HtmlTag.Thead)
        .Add(TableBodyEndTagAction.Table, HtmlTag.Table)
        .Add(
            TableBodyEndTagAction.Ignored,
            HtmlTag.Body,
            HtmlTag.Caption,
            HtmlTag.Col,
            HtmlTag.Colgroup,
            HtmlTag.Html,
            HtmlTag.Td,
            HtmlTag.Th,
            HtmlTag.Tr);

    private static readonly TagActions<RowEndTagAction> RowEndTagActions = new TagActions<RowEndTagAction>()
        .Add(RowEndTagAction.Row, HtmlTag.Tr)
        .Add(RowEndTagAction.Table, HtmlTag.Table)
        .Add(RowEndTagAction.Section, HtmlTag.Tbody, HtmlTag.Tfoot, HtmlTag.Thead)
        .Add(
            RowEndTagAction.Ignored,
            HtmlTag.Body,
            HtmlTag.Caption,
            HtmlTag.Col,
            HtmlTag.Colgroup,
            HtmlTag.Html,
            HtmlTag.Td,
            HtmlTag.Th);

    private static readonly TagActions<CellEndTagAction> CellEndTagActions = new TagActions<CellEndTagAction>()
        .Add(CellEndTagAction.Cell, HtmlTag.Td, HtmlTag.Th)
        .Add(
            CellEndTagAction.TableOrTablePart,
            HtmlTag.Table,
            HtmlTag.Tr,
            HtmlTag.Tbody,
            HtmlTag.Tfoot,
            HtmlTag.Thead)
        .Add(CellEndTagAction.Ignored, HtmlTag.Body, HtmlTag.Caption, HtmlTag.Col, HtmlTag.Colgroup, HtmlTag.Html);

    private enum TableStartTagAction
    {
        AnyOther,
        Caption,
        ColumnGroup,
        Column,
        Section,
        CellOrRow,
        Table,
        HeadContent,
        Input,
        Form,
    }

    private enum ColumnGroupStartTagAction
    {
        AnyOther,
        Html,
        Column,
        Template,
    }

    private enum TableBodyStartTagAction
    {
        AnyOther,
        Row,
        Cell,
        TablePart,
    }

    private enum RowStartTagAction
    {
        AnyOther,
        Cell,
        RowOrTablePart,
    }

    private enum TableEndTagAction
    {
        AnyOther,
        Table,
        Ignored,
    }

    private enum CaptionEndTagAction
    {
        AnyOther,
        Caption,
        Table,
        Ignored,
    }

    private enum ColumnGroupEndTagAction
    {
        AnyOther,
        ColumnGroup,
        Ignored,
        Template,
    }

    private enum TableBodyEndTagAction
    {
        AnyOther,
        Section,
        Table,
        Ignored,
    }

    private enum RowEndTagAction
    {
        AnyOther,
        Row,
        Table,
        Section,
        Ignored,
    }

    private enum CellEndTagAction
    {
        AnyOther,
        Cell,
        TableOrTablePart,
        Ignored,
    }

    // These start tags end the caption or cell that contains them.
    private static bool IsTablePart(HtmlTag tag)
    {
        return tag is HtmlTag.Caption or HtmlTag.Col or HtmlTag.Colgroup or HtmlTag.Tbody or HtmlTag.Tfoot or HtmlTag.Thead or HtmlTag.Td or HtmlTag.Th or HtmlTag.Tr;
    }

    private static bool IsHiddenInput(in HtmlTagToken token)
    {
        var type = token.Attributes.GetValue(HtmlAttribute.Type);
        return type is not null && Ascii.EqualsIgnoreCase(type, "hidden");
    }

    // The methods that close a part of the table return false if that part is not open. This only happens in fragments
    // and templates.
    private bool CloseTable()
    {
        if (!_openElements.IsInTableScope(HtmlTag.Table))
        {
            return false;
        }

        _openElements.PopUntilPopped(HtmlTag.Table);
        ResetInsertionMode();
        return true;
    }

    private bool CloseCaption()
    {
        if (!_openElements.IsInTableScope(HtmlTag.Caption))
        {
            return false;
        }

        _openElements.PopUntilPopped(HtmlTag.Caption);
        _activeFormattingElements.ClearToLastMarker();
        _insertionMode = HtmlInsertionMode.InTable;
        return true;
    }

    private bool CloseColumnGroup()
    {
        if (_openElements.IsAtRoot || _openElements.Current.Tag is HtmlTag.Template)
        {
            return false;
        }

        _openElements.Pop();
        _insertionMode = HtmlInsertionMode.InTable;
        return true;
    }

    private bool CloseTableSection()
    {
        if (!_openElements.HasTableSectionInTableScope())
        {
            return false;
        }

        _openElements.PopToTableBodyContext();
        _openElements.Pop();
        _insertionMode = HtmlInsertionMode.InTable;
        return true;
    }

    private bool CloseRow()
    {
        if (!_openElements.IsInTableScope(HtmlTag.Tr))
        {
            return false;
        }

        _openElements.PopToTableRowContext();
        _openElements.Pop();
        _insertionMode = HtmlInsertionMode.InTableBody;
        return true;
    }

    private bool CloseCell()
    {
        if (_openElements.IsInTableScope(HtmlTag.Td))
        {
            CloseCell(HtmlTag.Td);
            return true;
        }

        if (_openElements.IsInTableScope(HtmlTag.Th))
        {
            CloseCell(HtmlTag.Th);
            return true;
        }

        return false;
    }

    private void CloseCell(HtmlTag tag)
    {
        _openElements.PopUntilPopped(tag);
        _activeFormattingElements.ClearToLastMarker();
        _insertionMode = HtmlInsertionMode.InRow;
    }

    private void InsertColumnGroup(in HtmlTagToken token)
    {
        _openElements.PopToTableContext();
        _site.InsertElement(token);
        _insertionMode = HtmlInsertionMode.InColumnGroup;
    }

    private void InsertTableSection(in HtmlTagToken token)
    {
        _openElements.PopToTableContext();
        _site.InsertElement(token);
        _insertionMode = HtmlInsertionMode.InTableBody;
    }

    private void InsertRow(in HtmlTagToken token)
    {
        _openElements.PopToTableBodyContext();
        _site.InsertElement(token);
        _insertionMode = HtmlInsertionMode.InRow;
    }

    private TokenDisposition ProcessStartTagInTable(in HtmlTagToken token)
    {
        var action = TableStartTagActions.GetAction(token.Tag);
        switch (action)
        {
            case TableStartTagAction.Caption:
                _openElements.PopToTableContext();
                _activeFormattingElements.AddMarker();
                _site.InsertElement(token);
                _insertionMode = HtmlInsertionMode.InCaption;
                return TokenDisposition.Done;
            case TableStartTagAction.ColumnGroup:
                InsertColumnGroup(token);
                return TokenDisposition.Done;
            case TableStartTagAction.Column:
                InsertColumnGroup(new HtmlTagToken(HtmlTag.Colgroup));
                return TokenDisposition.Reprocess;
            case TableStartTagAction.Section:
                InsertTableSection(token);
                return TokenDisposition.Done;
            case TableStartTagAction.CellOrRow:
                InsertTableSection(new HtmlTagToken(HtmlTag.Tbody));
                return TokenDisposition.Reprocess;
            case TableStartTagAction.Table:
                return CloseTable()
                    ? TokenDisposition.Reprocess
                    : TokenDisposition.Done;
            case TableStartTagAction.HeadContent:
                ProcessHeadContent(token);
                return TokenDisposition.Done;
            case TableStartTagAction.Input:
                if (IsHiddenInput(token))
                {
                    _site.InsertVoidElement(token);
                    return TokenDisposition.Done;
                }

                return ProcessMisplacedStartTag(token);
            case TableStartTagAction.Form:
                InsertEmptyForm(token);
                return TokenDisposition.Done;
            case TableStartTagAction.AnyOther:
                return ProcessMisplacedStartTag(token);
            default:
                throw new UnreachableException();
        }
    }

    // A <form> directly inside of a table stays there, but the rows after it are not its children.
    private void InsertEmptyForm(in HtmlTagToken token)
    {
        var isInTemplate = _openElements.HasTemplate();
        if (_site.Form is null || isInTemplate)
        {
            _site.InsertForm(token, isInTemplate);
            _openElements.Pop();
        }
    }

    private TokenDisposition ProcessMisplacedStartTag(in HtmlTagToken token)
    {
        _site.RedirectsToFosterParent = true;
        var disposition = ProcessStartTagInBody(token);
        _site.RedirectsToFosterParent = false;
        return disposition;
    }

    private TokenDisposition ProcessStartTagInCaption(in HtmlTagToken token)
    {
        if (!IsTablePart(token.Tag))
        {
            return ProcessStartTagInBody(token);
        }

        return CloseCaption()
            ? TokenDisposition.Reprocess
            : TokenDisposition.Done;
    }

    private TokenDisposition ProcessStartTagInColumnGroup(in HtmlTagToken token)
    {
        var action = ColumnGroupStartTagActions.GetAction(token.Tag);
        switch (action)
        {
            case ColumnGroupStartTagAction.Html:
                MergeHtml(token);
                return TokenDisposition.Done;
            case ColumnGroupStartTagAction.Column:
                _site.InsertVoidElement(token);
                return TokenDisposition.Done;
            case ColumnGroupStartTagAction.Template:
                InsertTemplate(token);
                return TokenDisposition.Done;
            case ColumnGroupStartTagAction.AnyOther:
                return CloseColumnGroup()
                    ? TokenDisposition.Reprocess
                    : TokenDisposition.Done;
            default:
                throw new UnreachableException();
        }
    }

    private TokenDisposition ProcessStartTagInTableBody(in HtmlTagToken token)
    {
        var action = TableBodyStartTagActions.GetAction(token.Tag);
        switch (action)
        {
            case TableBodyStartTagAction.Row:
                InsertRow(token);
                return TokenDisposition.Done;
            case TableBodyStartTagAction.Cell:
                InsertRow(new HtmlTagToken(HtmlTag.Tr));
                return TokenDisposition.Reprocess;
            case TableBodyStartTagAction.TablePart:
                return CloseTableSection()
                    ? TokenDisposition.Reprocess
                    : TokenDisposition.Done;
            case TableBodyStartTagAction.AnyOther:
                return ProcessStartTagInTable(token);
            default:
                throw new UnreachableException();
        }
    }

    private TokenDisposition ProcessStartTagInRow(in HtmlTagToken token)
    {
        var action = RowStartTagActions.GetAction(token.Tag);
        switch (action)
        {
            case RowStartTagAction.Cell:
                _openElements.PopToTableRowContext();
                _site.InsertElement(token);
                _insertionMode = HtmlInsertionMode.InCell;
                _activeFormattingElements.AddMarker();
                return TokenDisposition.Done;
            case RowStartTagAction.RowOrTablePart:
                return CloseRow()
                    ? TokenDisposition.Reprocess
                    : TokenDisposition.Done;
            case RowStartTagAction.AnyOther:
                return ProcessStartTagInTable(token);
            default:
                throw new UnreachableException();
        }
    }

    private TokenDisposition ProcessStartTagInCell(in HtmlTagToken token)
    {
        if (!IsTablePart(token.Tag))
        {
            return ProcessStartTagInBody(token);
        }

        return CloseCell()
            ? TokenDisposition.Reprocess
            : TokenDisposition.Done;
    }

    private TokenDisposition ProcessEndTagInTable(ElementName name)
    {
        var action = TableEndTagActions.GetAction(name.Tag);
        switch (action)
        {
            case TableEndTagAction.Table:
                CloseTable();
                return TokenDisposition.Done;
            case TableEndTagAction.Ignored:
                return TokenDisposition.Done;
            case TableEndTagAction.AnyOther:
                _site.RedirectsToFosterParent = true;
                var disposition = ProcessEndTagInBody(name);
                _site.RedirectsToFosterParent = false;
                return disposition;
            default:
                throw new UnreachableException();
        }
    }

    private TokenDisposition ProcessEndTagInCaption(ElementName name)
    {
        var action = CaptionEndTagActions.GetAction(name.Tag);
        switch (action)
        {
            case CaptionEndTagAction.Caption:
                CloseCaption();
                return TokenDisposition.Done;
            case CaptionEndTagAction.Table:
                return CloseCaption()
                    ? TokenDisposition.Reprocess
                    : TokenDisposition.Done;
            case CaptionEndTagAction.Ignored:
                return TokenDisposition.Done;
            case CaptionEndTagAction.AnyOther:
                return ProcessEndTagInBody(name);
            default:
                throw new UnreachableException();
        }
    }

    private TokenDisposition ProcessEndTagInColumnGroup(HtmlTag tag)
    {
        var action = ColumnGroupEndTagActions.GetAction(tag);
        switch (action)
        {
            case ColumnGroupEndTagAction.ColumnGroup:
                CloseColumnGroup();
                return TokenDisposition.Done;
            case ColumnGroupEndTagAction.Ignored:
                return TokenDisposition.Done;
            case ColumnGroupEndTagAction.Template:
                CloseTemplate();
                return TokenDisposition.Done;
            case ColumnGroupEndTagAction.AnyOther:
                return CloseColumnGroup()
                    ? TokenDisposition.Reprocess
                    : TokenDisposition.Done;
            default:
                throw new UnreachableException();
        }
    }

    private TokenDisposition ProcessEndTagInTableBody(ElementName name)
    {
        var action = TableBodyEndTagActions.GetAction(name.Tag);
        switch (action)
        {
            case TableBodyEndTagAction.Section:
                if (_openElements.IsInTableScope(name.Tag))
                {
                    CloseTableSection();
                }

                return TokenDisposition.Done;
            case TableBodyEndTagAction.Table:
                return CloseTableSection()
                    ? TokenDisposition.Reprocess
                    : TokenDisposition.Done;
            case TableBodyEndTagAction.Ignored:
                return TokenDisposition.Done;
            case TableBodyEndTagAction.AnyOther:
                return ProcessEndTagInTable(name);
            default:
                throw new UnreachableException();
        }
    }

    private TokenDisposition ProcessEndTagInRow(ElementName name)
    {
        var action = RowEndTagActions.GetAction(name.Tag);
        switch (action)
        {
            case RowEndTagAction.Row:
                CloseRow();
                return TokenDisposition.Done;
            case RowEndTagAction.Table:
                return CloseRow()
                    ? TokenDisposition.Reprocess
                    : TokenDisposition.Done;
            case RowEndTagAction.Section:
                return _openElements.IsInTableScope(name.Tag) && CloseRow()
                    ? TokenDisposition.Reprocess
                    : TokenDisposition.Done;
            case RowEndTagAction.Ignored:
                return TokenDisposition.Done;
            case RowEndTagAction.AnyOther:
                return ProcessEndTagInTable(name);
            default:
                throw new UnreachableException();
        }
    }

    private TokenDisposition ProcessEndTagInCell(ElementName name)
    {
        var action = CellEndTagActions.GetAction(name.Tag);
        switch (action)
        {
            case CellEndTagAction.Cell:
                if (_openElements.IsInTableScope(name.Tag))
                {
                    CloseCell(name.Tag);
                }

                return TokenDisposition.Done;
            case CellEndTagAction.TableOrTablePart:
                return _openElements.IsInTableScope(name.Tag) && CloseCell()
                    ? TokenDisposition.Reprocess
                    : TokenDisposition.Done;
            case CellEndTagAction.Ignored:
                return TokenDisposition.Done;
            case CellEndTagAction.AnyOther:
                return ProcessEndTagInBody(name);
            default:
                throw new UnreachableException();
        }
    }
}
