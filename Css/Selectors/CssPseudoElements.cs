// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Frozen;

namespace HyperText.Css.Selectors;

// Finds pseudo-elements by their names, and knows which of them can follow each other.
internal static class CssPseudoElements
{
    private const string InnerElementPrefix = "-webkit-";

    // The inner elements that Chromium has. "@supports" is false for all others.
    private static readonly FrozenSet<string> KnownInnerElements = FrozenSet.Create(StringComparer.Ordinal,
        "cue", "-internal-media-controls-overlay-cast-button", "-webkit-calendar-picker-indicator", "-webkit-color-swatch",
        "-webkit-color-swatch-wrapper", "-webkit-date-and-time-value", "-webkit-datetime-edit", "-webkit-datetime-edit-ampm-field",
        "-webkit-datetime-edit-day-field", "-webkit-datetime-edit-fields-wrapper", "-webkit-datetime-edit-hour-field",
        "-webkit-datetime-edit-millisecond-field", "-webkit-datetime-edit-minute-field", "-webkit-datetime-edit-month-field",
        "-webkit-datetime-edit-second-field", "-webkit-datetime-edit-text", "-webkit-datetime-edit-week-field",
        "-webkit-datetime-edit-year-field", "-webkit-file-upload-button", "-webkit-inner-spin-button", "-webkit-input-placeholder",
        "-webkit-media-controls", "-webkit-media-controls-current-time-display", "-webkit-media-controls-enclosure",
        "-webkit-media-controls-fullscreen-button", "-webkit-media-controls-mute-button", "-webkit-media-controls-overlay-enclosure",
        "-webkit-media-controls-overlay-play-button", "-webkit-media-controls-panel", "-webkit-media-controls-play-button",
        "-webkit-media-controls-timeline", "-webkit-media-controls-timeline-container", "-webkit-media-controls-time-remaining-display",
        "-webkit-media-controls-toggle-closed-captions-button", "-webkit-media-controls-volume-slider", "-webkit-media-slider-container",
        "-webkit-media-slider-thumb", "-webkit-media-text-track-container", "-webkit-media-text-track-display",
        "-webkit-media-text-track-region", "-webkit-media-text-track-region-container", "-webkit-meter-bar",
        "-webkit-meter-even-less-good-value", "-webkit-meter-inner-element", "-webkit-meter-optimum-value", "-webkit-meter-suboptimum-value",
        "-webkit-progress-bar", "-webkit-progress-inner-element", "-webkit-progress-value", "-webkit-search-cancel-button",
        "-webkit-slider-container", "-webkit-slider-runnable-track", "-webkit-slider-thumb", "-webkit-textfield-decoration-container");

    // The name is in lowercase. The result is null for an unknown name.
    public static CssPseudoElement? Find(string name, bool hasArguments)
    {
        return hasArguments
            ? FindWithArguments(name)
            : FindWithoutArguments(name);
    }

    // The name in a style sheet, but not its colons. An inner element has a name of its own
    // instead.
    public static string GetName(CssPseudoElement pseudoElement)
    {
        return pseudoElement switch
        {
            CssPseudoElement.After => "after",
            CssPseudoElement.Backdrop => "backdrop",
            CssPseudoElement.Before => "before",
            CssPseudoElement.Checkmark => "checkmark",
            CssPseudoElement.Column => "column",
            CssPseudoElement.Cue => "cue",
            CssPseudoElement.DetailsContent => "details-content",
            CssPseudoElement.FileSelectorButton => "file-selector-button",
            CssPseudoElement.FirstLetter => "first-letter",
            CssPseudoElement.FirstLine => "first-line",
            CssPseudoElement.GrammarError => "grammar-error",
            CssPseudoElement.Highlight => "highlight",
            CssPseudoElement.InterestButton => "interest-button",
            CssPseudoElement.Marker => "marker",
            CssPseudoElement.Part => "part",
            CssPseudoElement.PermissionIcon => "permission-icon",
            CssPseudoElement.Picker => "picker",
            CssPseudoElement.PickerIcon => "picker-icon",
            CssPseudoElement.Placeholder => "placeholder",
            CssPseudoElement.ScrollButton => "scroll-button",
            CssPseudoElement.ScrollButtonBlockStart => "scroll-button(block-start)",
            CssPseudoElement.ScrollButtonInlineStart => "scroll-button(inline-start)",
            CssPseudoElement.ScrollButtonInlineEnd => "scroll-button(inline-end)",
            CssPseudoElement.ScrollButtonBlockEnd => "scroll-button(block-end)",
            CssPseudoElement.ScrollMarker => "scroll-marker",
            CssPseudoElement.ScrollMarkerGroup => "scroll-marker-group",
            CssPseudoElement.SearchText => "search-text",
            CssPseudoElement.Selection => "selection",
            CssPseudoElement.SelectListbox => "select-listbox",
            CssPseudoElement.Slotted => "slotted",
            CssPseudoElement.SpellingError => "spelling-error",
            CssPseudoElement.TargetText => "target-text",
            CssPseudoElement.ViewTransition => "view-transition",
            CssPseudoElement.ViewTransitionGroup => "view-transition-group",
            CssPseudoElement.ViewTransitionGroupChildren => "view-transition-group-children",
            CssPseudoElement.ViewTransitionImagePair => "view-transition-image-pair",
            CssPseudoElement.ViewTransitionNew => "view-transition-new",
            CssPseudoElement.ViewTransitionOld => "view-transition-old",
            CssPseudoElement.Resizer => "-webkit-resizer",
            CssPseudoElement.Scrollbar => "-webkit-scrollbar",
            CssPseudoElement.ScrollbarButton => "-webkit-scrollbar-button",
            CssPseudoElement.ScrollbarCorner => "-webkit-scrollbar-corner",
            CssPseudoElement.ScrollbarThumb => "-webkit-scrollbar-thumb",
            CssPseudoElement.ScrollbarTrack => "-webkit-scrollbar-track",
            CssPseudoElement.ScrollbarTrackPiece => "-webkit-scrollbar-track-piece",
            _ => throw new ArgumentOutOfRangeException(nameof(pseudoElement), pseudoElement, "The pseudo-element does not have a fixed name."),
        };
    }

    // Style sheets of the first CSS versions use these with a single colon.
    public static bool AllowsSingleColon(CssPseudoElement pseudoElement)
    {
        return pseudoElement is CssPseudoElement.Before or CssPseudoElement.After or CssPseudoElement.FirstLetter or CssPseudoElement.FirstLine;
    }

    public static bool IsKnownInnerElement(string name)
    {
        return KnownInnerElements.Contains(name);
    }

    // Most pseudo-elements belong to the element of their compound. The others stand for a
    // different element.
    public static CssCombinator GetImpliedCombinator(CssPseudoElement pseudoElement)
    {
        if (pseudoElement is CssPseudoElement.Slotted)
        {
            return CssCombinator.SlottedElement;
        }

        if (pseudoElement is CssPseudoElement.Part)
        {
            return CssCombinator.Part;
        }

        var isInside = pseudoElement is CssPseudoElement.InnerElement or CssPseudoElement.Cue or CssPseudoElement.Placeholder
            or CssPseudoElement.FileSelectorButton;
        return isInside || IsElement(pseudoElement)
            ? CssCombinator.InnerElement
            : CssCombinator.None;
    }

    // Whether a second pseudo-element can follow in the same compound, as in "::part(a)::before".
    public static bool IsValidAfter(CssPseudoElement next, CssPseudoElement pseudoElement)
    {
        if (pseudoElement is CssPseudoElement.Part || IsElement(pseudoElement))
        {
            return next is not (CssPseudoElement.Part or CssPseudoElement.Slotted);
        }

        return next switch
        {
            CssPseudoElement.ScrollMarker when pseudoElement is CssPseudoElement.Column => true,
            CssPseudoElement.Marker when pseudoElement is CssPseudoElement.After or CssPseudoElement.Before => true,
            _ => pseudoElement is CssPseudoElement.Slotted && IsInTree(next),
        };
    }

    // These stand for an actual element inside of another one, and not only for a box.
    public static bool IsElement(CssPseudoElement pseudoElement)
    {
        return pseudoElement is CssPseudoElement.DetailsContent or CssPseudoElement.Picker or CssPseudoElement.PermissionIcon or CssPseudoElement.SelectListbox;
    }

    private static CssPseudoElement? FindWithArguments(string name)
    {
        return name switch
        {
            "cue" => CssPseudoElement.Cue,
            "highlight" => CssPseudoElement.Highlight,
            "part" => CssPseudoElement.Part,
            "picker" => CssPseudoElement.Picker,
            "scroll-button" => CssPseudoElement.ScrollButton,
            "slotted" => CssPseudoElement.Slotted,
            "view-transition-group" => CssPseudoElement.ViewTransitionGroup,
            "view-transition-group-children" => CssPseudoElement.ViewTransitionGroupChildren,
            "view-transition-image-pair" => CssPseudoElement.ViewTransitionImagePair,
            "view-transition-new" => CssPseudoElement.ViewTransitionNew,
            "view-transition-old" => CssPseudoElement.ViewTransitionOld,
            _ => null,
        };
    }

    private static CssPseudoElement? FindWithoutArguments(string name)
    {
        return name switch
        {
            "-internal-media-controls-overlay-cast-button" => CssPseudoElement.InnerElement,
            "-webkit-resizer" => CssPseudoElement.Resizer,
            "-webkit-scrollbar" => CssPseudoElement.Scrollbar,
            "-webkit-scrollbar-button" => CssPseudoElement.ScrollbarButton,
            "-webkit-scrollbar-corner" => CssPseudoElement.ScrollbarCorner,
            "-webkit-scrollbar-thumb" => CssPseudoElement.ScrollbarThumb,
            "-webkit-scrollbar-track" => CssPseudoElement.ScrollbarTrack,
            "-webkit-scrollbar-track-piece" => CssPseudoElement.ScrollbarTrackPiece,
            "after" => CssPseudoElement.After,
            "backdrop" => CssPseudoElement.Backdrop,
            "before" => CssPseudoElement.Before,
            "checkmark" => CssPseudoElement.Checkmark,
            "column" => CssPseudoElement.Column,
            "cue" => CssPseudoElement.InnerElement,
            "details-content" => CssPseudoElement.DetailsContent,
            "file-selector-button" => CssPseudoElement.FileSelectorButton,
            "first-letter" => CssPseudoElement.FirstLetter,
            "first-line" => CssPseudoElement.FirstLine,
            "grammar-error" => CssPseudoElement.GrammarError,
            "interest-button" => CssPseudoElement.InterestButton,
            "marker" => CssPseudoElement.Marker,
            "permission-icon" => CssPseudoElement.PermissionIcon,
            "picker-icon" => CssPseudoElement.PickerIcon,
            "placeholder" => CssPseudoElement.Placeholder,
            "scroll-marker" => CssPseudoElement.ScrollMarker,
            "scroll-marker-group" => CssPseudoElement.ScrollMarkerGroup,
            "search-text" => CssPseudoElement.SearchText,
            "selection" => CssPseudoElement.Selection,
            "select-listbox" => CssPseudoElement.SelectListbox,
            "spelling-error" => CssPseudoElement.SpellingError,
            "target-text" => CssPseudoElement.TargetText,
            "view-transition" => CssPseudoElement.ViewTransition,
            _ => FindInnerElement(name),
        };
    }

    // The names of pseudo-classes are not valid here, even if they start with the prefix.
    private static CssPseudoElement? FindInnerElement(string name)
    {
        return name.StartsWith(InnerElementPrefix, StringComparison.Ordinal) && CssPseudoClasses.Find(name, false) is null
            ? CssPseudoElement.InnerElement
            : null;
    }

    // Whether the pseudo-element has a place in the tree of boxes, unlike a highlight or a part of
    // a scroll bar.
    private static bool IsInTree(CssPseudoElement pseudoElement)
    {
        var isBox = pseudoElement is CssPseudoElement.After or CssPseudoElement.Backdrop or CssPseudoElement.Before or CssPseudoElement.Checkmark
            or CssPseudoElement.FileSelectorButton or CssPseudoElement.InterestButton or CssPseudoElement.Marker or CssPseudoElement.PickerIcon
            or CssPseudoElement.Placeholder or CssPseudoElement.ScrollButton or CssPseudoElement.ScrollMarker or CssPseudoElement.ScrollMarkerGroup;
        var isForViewTransition = pseudoElement is CssPseudoElement.ViewTransition or CssPseudoElement.ViewTransitionGroup
            or CssPseudoElement.ViewTransitionGroupChildren or CssPseudoElement.ViewTransitionImagePair or CssPseudoElement.ViewTransitionNew
            or CssPseudoElement.ViewTransitionOld;
        return isBox || isForViewTransition || IsElement(pseudoElement);
    }
}
