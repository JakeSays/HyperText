// Copyright 2023 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Text;
using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;

namespace HyperText.Layout.Inline;

// Adds a small space between ideographs and other letters, as the property "text-autospace"
// demands. See https://unicode.org/reports/tr59/.
internal sealed class AutomaticSpacing
{
    private readonly InlineContent _content;

    // The characters of the current item that get a space before them
    private readonly List<int> _characters = [];
    private int _index = -1;

    // Whether the current item and the one before it do not have such spaces.
    private bool _isDisabled;
    private bool _isPreviousDisabled;

    private InlineItem Item => _content.Items[_index];

    private AutomaticSpacing(InlineContent content)
    {
        _content = content;
    }

    public static void Apply(InlineContent content)
    {
        if (content.Items.Exists(static item => item.Kind is InlineItemKind.Text && item.Style.Text.TextAutospace is not CssValueKeyword.NoAutospace)
            && SpacingKinds.CanHaveIdeographs(content.Text))
        {
            new AutomaticSpacing(content).Apply();
        }
    }

    // Annotations do not have an influence on the text around them, so an accent, which does not
    // count, replaces each of their characters.
    private static string HideAnnotations(InlineContent content)
    {
        const char Accent = '\u0300';
        var text = content.Text.ToCharArray();
        var depth = 0;
        foreach (var item in content.Items)
        {
            if (depth > 0 || IsRubyItem(item))
            {
                text.AsSpan()[item.Start..item.End].Fill(Accent);
            }

            if (item.Node is not LayoutInline { IsRubyAnnotation: true })
            {
                continue;
            }

            if (item.Kind is InlineItemKind.OpenTag)
            {
                depth++;
            }
            else if (item.Kind is InlineItemKind.CloseTag)
            {
                depth--;
            }
        }

        return new string(text);
    }

    private static bool IsRubyItem(InlineItem item)
    {
        return item.Kind is InlineItemKind.OpenRubyColumn or InlineItemKind.CloseRubyColumn or InlineItemKind.RubyPlaceholder;
    }

    private void Apply()
    {
        var text = _content.HasRuby
            ? HideAnnotations(_content)
            : _content.Text;
        var isChinese = SpacingKinds.IsChinese(_content.Block.Style.Language);
        var previous = SpacingKind.Other;
        var index = 0;
        while (index < text.Length)
        {
            Rune.DecodeFromUtf16(text.AsSpan(index), out var character, out var length);
            if (SpacingKinds.IsAccent(character))
            {
                index += length;
                continue;
            }

            var kind = Resolve(SpacingKinds.Find(character), isChinese);
            var needsSpace = (previous is SpacingKind.Wide && kind is SpacingKind.Narrow)
                || (previous is SpacingKind.Narrow && kind is SpacingKind.Wide);
            if (needsSpace)
            {
                AddSpace(index);
                if (_isDisabled)
                {
                    previous = SpacingKind.Other;
                    index = Item.End;
                    continue;
                }
            }

            previous = kind;
            index += length;
        }

        if (_index >= 0)
        {
            ChangeShape(Item);
        }
    }

    private static SpacingKind Resolve(SpacingKind kind, bool isChinese)
    {
        if (kind is not SpacingKind.Conditional)
        {
            return kind;
        }

        return isChinese
            ? SpacingKind.Narrow
            : SpacingKind.Other;
    }

    // Upright letters are like ideographs, so they do not need a space.
    private static bool IsDisabled(InlineItem item)
    {
        return item.Shape is null
            || item.Style.Text.TextAutospace is not CssValueKeyword.Normal
            || item.Style.Text.HasUprightLetters;
    }

    // The current item is afterward the one with the character, or the one before it if that one
    // does not have such spaces.
    private void AddSpace(int character)
    {
        if (_index < 0)
        {
            MoveOn();
            while (_index + 1 < _content.Items.Count && IsBeforeCharacter(Item, character))
            {
                MoveOn();
            }

            if (_isDisabled || IsDisabledBefore(character))
            {
                return;
            }
        }

        if (character < Item.End)
        {
            _characters.Add(character);
            return;
        }

        // Between two items, the space usually belongs to the first one.
        var isAtEnd = character == Item.End && !Item.IsRightToLeft;
        var item = Item;
        while (character >= Item.End)
        {
            MoveOn();
        }

        var isDisabled = _isDisabled || IsDisabledBefore(character);
        if (isAtEnd && !isDisabled)
        {
            _characters.Add(character);
        }

        ChangeShape(item);
        if (!isAtEnd && !isDisabled)
        {
            _characters.Add(character);
        }
    }

    // Whether the first item to change follows after this one. In ruby text, empty items are
    // between the others.
    private bool IsBeforeCharacter(InlineItem item, int character)
    {
        return character > item.End
            || (_content.HasRuby && (item.Length == 0 || (character == item.End && item.Kind is not InlineItemKind.Text)));
    }

    private bool IsDisabledBefore(int character)
    {
        return _isPreviousDisabled && character == Item.Start;
    }

    private void MoveOn()
    {
        _isPreviousDisabled = _isDisabled;
        _index++;
        if (_content.HasRuby && (IsRubyItem(Item) || Item.Length == 0))
        {
            _isDisabled = false;
        }
        else if (Item.Length > 0)
        {
            _isDisabled = IsDisabled(Item);
        }
    }

    private void ChangeShape(InlineItem item)
    {
        if (_characters.Count > 0)
        {
            item.Shape = item.Shape!.AddAutomaticSpacing(_characters, _content.Fonts.GetAutomaticSpacing(item.Style));
            _characters.Clear();
        }
    }
}
