// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css.Selectors;

namespace HyperText.Style.Selectors;

// A scroll bar as the selectors after "::-webkit-scrollbar" see it
internal sealed class ScrollbarState
{
    public bool IsHorizontal { get; }

    // Whether the user can scroll in this direction.
    public bool IsEnabled { get; }

    // Whether there is a free area between this scroll bar and the other one.
    public bool HasCorner { get; }

    // The part that the mouse points at, and the one that it presses
    public ScrollbarPart HoveredPart { get; }

    public ScrollbarPart PressedPart { get; }

    public ScrollbarState(
        bool isHorizontal,
        bool isEnabled,
        bool hasCorner,
        ScrollbarPart hoveredPart = ScrollbarPart.None,
        ScrollbarPart pressedPart = ScrollbarPart.None)
    {
        IsHorizontal = isHorizontal;
        IsEnabled = isEnabled;
        HasCorner = hasCorner;
        HoveredPart = hoveredPart;
        PressedPart = pressedPart;
    }

    // Whether a pseudo-class matches a part of the scroll bar.
    public bool Matches(CssPseudoClass pseudoClass, ScrollbarPart part)
    {
        return pseudoClass switch
        {
            CssPseudoClass.Enabled => IsEnabled,
            CssPseudoClass.Disabled => !IsEnabled,
            CssPseudoClass.Hover => Includes(part, HoveredPart),
            CssPseudoClass.Active => Includes(part, PressedPart),
            CssPseudoClass.Horizontal => IsHorizontal,
            CssPseudoClass.Vertical => !IsHorizontal,
            CssPseudoClass.Decrement => part is ScrollbarPart.StartBackButton or ScrollbarPart.EndBackButton or ScrollbarPart.BackTrack,
            CssPseudoClass.Increment => part is ScrollbarPart.StartForwardButton or ScrollbarPart.EndForwardButton or ScrollbarPart.ForwardTrack,
            CssPseudoClass.Start => part is ScrollbarPart.StartBackButton or ScrollbarPart.StartForwardButton or ScrollbarPart.BackTrack,
            CssPseudoClass.End => part is ScrollbarPart.EndBackButton or ScrollbarPart.EndForwardButton or ScrollbarPart.ForwardTrack,

            // The usual scroll bars have one button at each end.
            CssPseudoClass.SingleButton => part is ScrollbarPart.StartBackButton or ScrollbarPart.EndForwardButton or ScrollbarPart.BackTrack
                or ScrollbarPart.ForwardTrack,
            CssPseudoClass.CornerPresent => HasCorner,

            // As in Chrome, everything else never matches, for example "double-button".
            _ => false,
        };
    }

    private static bool Includes(ScrollbarPart part, ScrollbarPart target)
    {
        return part switch
        {
            ScrollbarPart.Bar => target is not ScrollbarPart.None,
            ScrollbarPart.Track => target is ScrollbarPart.BackTrack or ScrollbarPart.Thumb or ScrollbarPart.ForwardTrack,
            ScrollbarPart.None or
            ScrollbarPart.StartBackButton or
            ScrollbarPart.StartForwardButton or
            ScrollbarPart.BackTrack or
            ScrollbarPart.Thumb or
            ScrollbarPart.ForwardTrack or
            ScrollbarPart.EndBackButton or
            ScrollbarPart.EndForwardButton => part == target,
            _ => throw new ArgumentOutOfRangeException(nameof(part), part, "The part is not defined."),
        };
    }
}
