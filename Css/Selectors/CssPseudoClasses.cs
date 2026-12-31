// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

namespace HyperText.Css.Selectors;

// Finds pseudo-classes by their names, and knows after which pseudo-elements they are valid.
internal static class CssPseudoClasses
{
    // The name is in lowercase. The result is null for an unknown name.
    public static CssPseudoClass? Find(string name, bool hasArguments)
    {
        return hasArguments
            ? FindWithArguments(name)
            : FindWithoutArguments(name);
    }

    public static bool IsValidAfter(CssPseudoClass pseudoClass, CssPseudoElement pseudoElement)
    {
        // A column is only a place for a scroll marker.
        if (pseudoElement is CssPseudoElement.Column)
        {
            return false;
        }

        // These are always valid themselves. The selectors in their arguments are checked one by
        // one.
        if (pseudoClass is CssPseudoClass.Is or CssPseudoClass.Where or CssPseudoClass.Not)
        {
            return true;
        }

        if (pseudoElement is >= CssPseudoElement.Resizer and <= CssPseudoElement.ScrollbarTrackPiece)
        {
            return IsForScrollbar(pseudoClass);
        }

        if (pseudoElement is CssPseudoElement.Part || CssPseudoElements.IsElement(pseudoElement))
        {
            return IsLocal(pseudoClass);
        }

        var allowsUserAction = pseudoElement is CssPseudoElement.InnerElement or CssPseudoElement.FileSelectorButton or CssPseudoElement.ScrollMarker
            or CssPseudoElement.ScrollButton;
        if (allowsUserAction && IsUserAction(pseudoClass))
        {
            return true;
        }

        var isForViewTransition = pseudoElement is CssPseudoElement.ViewTransitionGroup or CssPseudoElement.ViewTransitionGroupChildren
            or CssPseudoElement.ViewTransitionImagePair or CssPseudoElement.ViewTransitionOld or CssPseudoElement.ViewTransitionNew;
        return pseudoClass switch
        {
            CssPseudoClass.OnlyChild => isForViewTransition,
            CssPseudoClass.WindowInactive => pseudoElement is CssPseudoElement.Selection,
            CssPseudoClass.Current => pseudoElement is CssPseudoElement.SearchText,
            CssPseudoClass.FocusWithin or CssPseudoClass.Hover => pseudoElement is CssPseudoElement.ScrollMarkerGroup,
            CssPseudoClass.TargetCurrent or CssPseudoClass.TargetBefore or CssPseudoClass.TargetAfter => pseudoElement is CssPseudoElement.ScrollMarker,
            CssPseudoClass.Disabled or CssPseudoClass.Enabled => pseudoElement is CssPseudoElement.ScrollButton,
            CssPseudoClass.InThemedField => pseudoElement is CssPseudoElement.InnerElement,
            _ => false,
        };
    }

    private static CssPseudoClass? FindWithArguments(string name)
    {
        return name switch
        {
            "-webkit-any" => CssPseudoClass.Any,
            "active-view-transition-type" => CssPseudoClass.ActiveViewTransitionType,
            "dir" => CssPseudoClass.Dir,
            "has" => CssPseudoClass.Has,
            "host" => CssPseudoClass.Host,
            "host-context" => CssPseudoClass.HostContext,
            "is" => CssPseudoClass.Is,
            "lang" => CssPseudoClass.Lang,
            "not" => CssPseudoClass.Not,
            "nth-child" => CssPseudoClass.NthChild,
            "nth-last-child" => CssPseudoClass.NthLastChild,
            "nth-last-of-type" => CssPseudoClass.NthLastOfType,
            "nth-of-type" => CssPseudoClass.NthOfType,
            "state" => CssPseudoClass.State,
            "where" => CssPseudoClass.Where,
            _ => null,
        };
    }

    private static CssPseudoClass? FindWithoutArguments(string name)
    {
        return name switch
        {
            "-internal-autofill-previewed" => CssPseudoClass.Internal,
            "-internal-autofill-selected" => CssPseudoClass.Internal,
            "-internal-dialog-in-top-layer" => CssPseudoClass.Internal,
            "-internal-has-datalist" => CssPseudoClass.HasDataList,
            "-internal-menulist-popover-with-menulist-anchor" => CssPseudoClass.Internal,
            "-internal-multi-select-focus" => CssPseudoClass.CurrentOption,
            "-internal-popover-in-top-layer" => CssPseudoClass.Internal,
            "-internal-relative-anchor" => CssPseudoClass.Internal,
            "-internal-select-has-slotted-button" => CssPseudoClass.Internal,
            "-internal-shadow-host-has-non-auto-appearance" => CssPseudoClass.InThemedField,
            "-internal-text-field" => CssPseudoClass.Internal,
            "-webkit-any-link" => CssPseudoClass.AnyLink,
            "-webkit-autofill" => CssPseudoClass.Autofill,
            "-webkit-drag" => CssPseudoClass.Drag,
            "-webkit-full-page-media" => CssPseudoClass.FullPageMedia,
            "-webkit-full-screen" => CssPseudoClass.Fullscreen,
            "-webkit-full-screen-ancestor" => CssPseudoClass.FullscreenAncestor,
            "active" => CssPseudoClass.Active,
            "active-view-transition" => CssPseudoClass.ActiveViewTransition,
            "any-link" => CssPseudoClass.AnyLink,
            "autofill" => CssPseudoClass.Autofill,
            "buffering" => CssPseudoClass.Buffering,
            "checked" => CssPseudoClass.Checked,
            "corner-present" => CssPseudoClass.CornerPresent,
            "current" => CssPseudoClass.Current,
            "decrement" => CssPseudoClass.Decrement,
            "default" => CssPseudoClass.Default,
            "defined" => CssPseudoClass.Defined,
            "disabled" => CssPseudoClass.Disabled,
            "double-button" => CssPseudoClass.DoubleButton,
            "empty" => CssPseudoClass.Empty,
            "enabled" => CssPseudoClass.Enabled,
            "end" => CssPseudoClass.End,
            "first-child" => CssPseudoClass.FirstChild,
            "first-of-type" => CssPseudoClass.FirstOfType,
            "focus" => CssPseudoClass.Focus,
            "focus-visible" => CssPseudoClass.FocusVisible,
            "focus-within" => CssPseudoClass.FocusWithin,
            "fullscreen" => CssPseudoClass.Fullscreen,
            "future" => CssPseudoClass.Future,
            "granted" => CssPseudoClass.PermissionGranted,
            "horizontal" => CssPseudoClass.Horizontal,
            "host" => CssPseudoClass.Host,
            "hover" => CssPseudoClass.Hover,
            "in-range" => CssPseudoClass.InRange,
            "increment" => CssPseudoClass.Increment,
            "indeterminate" => CssPseudoClass.Indeterminate,
            "interest-source" => CssPseudoClass.InterestSource,
            "interest-target" => CssPseudoClass.InterestTarget,
            "invalid" => CssPseudoClass.Invalid,
            "last-child" => CssPseudoClass.LastChild,
            "last-of-type" => CssPseudoClass.LastOfType,
            "link" => CssPseudoClass.Link,
            "modal" => CssPseudoClass.Modal,
            "muted" => CssPseudoClass.Muted,
            "navigation-source" => CssPseudoClass.NavigationSource,
            "no-button" => CssPseudoClass.NoButton,
            "only-child" => CssPseudoClass.OnlyChild,
            "only-of-type" => CssPseudoClass.OnlyOfType,
            "open" => CssPseudoClass.Open,
            "optional" => CssPseudoClass.Optional,
            "out-of-range" => CssPseudoClass.OutOfRange,
            "past" => CssPseudoClass.Past,
            "paused" => CssPseudoClass.Paused,
            "picture-in-picture" => CssPseudoClass.PictureInPicture,
            "placeholder-shown" => CssPseudoClass.PlaceholderShown,
            "playing" => CssPseudoClass.Playing,
            "popover-open" => CssPseudoClass.PopoverOpen,
            "read-only" => CssPseudoClass.ReadOnly,
            "read-write" => CssPseudoClass.ReadWrite,
            "required" => CssPseudoClass.Required,
            "root" => CssPseudoClass.Root,
            "scope" => CssPseudoClass.Scope,
            "seeking" => CssPseudoClass.Seeking,
            "single-button" => CssPseudoClass.SingleButton,
            "stalled" => CssPseudoClass.Stalled,
            "start" => CssPseudoClass.Start,
            "target" => CssPseudoClass.Target,
            "target-after" => CssPseudoClass.TargetAfter,
            "target-before" => CssPseudoClass.TargetBefore,
            "target-current" => CssPseudoClass.TargetCurrent,
            "unbounded" => CssPseudoClass.Unbounded,
            "user-invalid" => CssPseudoClass.UserInvalid,
            "user-valid" => CssPseudoClass.UserValid,
            "valid" => CssPseudoClass.Valid,
            "vertical" => CssPseudoClass.Vertical,
            "visited" => CssPseudoClass.Visited,
            "volume-locked" => CssPseudoClass.VolumeLocked,
            "window-inactive" => CssPseudoClass.WindowInactive,
            "xr-overlay" => CssPseudoClass.XrOverlay,
            _ => null,
        };
    }

    private static bool IsUserAction(CssPseudoClass pseudoClass)
    {
        return pseudoClass is CssPseudoClass.Hover or CssPseudoClass.Focus or CssPseudoClass.FocusVisible or CssPseudoClass.FocusWithin or CssPseudoClass.Active;
    }

    private static bool IsForScrollbar(CssPseudoClass pseudoClass)
    {
        return pseudoClass is CssPseudoClass.Enabled or CssPseudoClass.Disabled or CssPseudoClass.Hover or CssPseudoClass.Active
            || pseudoClass is >= CssPseudoClass.CornerPresent and <= CssPseudoClass.WindowInactive;
    }

    // Whether the pseudo-class depends only on the element itself, and not on its place in the
    // tree. The tree of a shadow root stays hidden, so only these are valid after "::part()".
    private static bool IsLocal(CssPseudoClass pseudoClass)
    {
        var isPosition = pseudoClass is CssPseudoClass.Empty or CssPseudoClass.FirstChild or CssPseudoClass.FirstOfType or CssPseudoClass.LastChild
            or CssPseudoClass.LastOfType or CssPseudoClass.NthChild or CssPseudoClass.NthLastChild or CssPseudoClass.NthLastOfType
            or CssPseudoClass.NthOfType or CssPseudoClass.OnlyChild or CssPseudoClass.OnlyOfType or CssPseudoClass.Root;
        var isRelation = pseudoClass is CssPseudoClass.Has or CssPseudoClass.Host or CssPseudoClass.HostContext or CssPseudoClass.Scope;
        var isForPart = pseudoClass is CssPseudoClass.Current or (>= CssPseudoClass.CornerPresent and < CssPseudoClass.WindowInactive);
        return !isPosition && !isRelation && !isForPart && pseudoClass is not CssPseudoClass.Any;
    }
}
