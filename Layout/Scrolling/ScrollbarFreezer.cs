// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Boxes;

namespace HyperText.Layout.Scrolling;

// Prevents that scroll bars appear and disappear forever. After a new scroll bar has changed the
// room for the content of a box, the scroll bars of all boxes in it stay the same during the next
// layout.
internal sealed class ScrollbarFreezer
{
    private int _count;

    // The box that has a new scroll bar, or null
    private LayoutBox? _root;
    private Scrollbars _rootScrollbars;

    // Starts the next layout of a box that already has some of its final scroll bars. The result is
    // true if the caller has to end it again.
    public bool Start(LayoutBox root, Scrollbars finalScrollbars)
    {
        if (_count > 0 || finalScrollbars is Scrollbars.None)
        {
            return false;
        }

        _root = root;
        _rootScrollbars = finalScrollbars;
        _count = 1;
        return true;
    }

    public void End()
    {
        _root = null;
        _rootScrollbars = Scrollbars.None;
        _count = 0;
    }

    // Keeps the scroll bars of all boxes until the matching call of "Leave".
    public void Enter()
    {
        _count++;
    }

    public void Leave()
    {
        _count--;
    }

    public bool IsFrozen(LayoutBox box, Scrollbars scrollbar)
    {
        return box == _root
            ? _rootScrollbars.HasFlag(scrollbar)
            : _count > 0;
    }
}
