// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

namespace HyperText.Css.Selectors;

// What the selector parser has to know about the selectors around the current one. The parser makes
// a copy before the argument of a pseudo-class, and puts it back at the end.
internal struct CssSelectorParserState
{
    // Inside of ":not()", ":has()" and most other arguments.
    public bool DisallowsPseudoElements { get; set; }

    // Inside of ":host()", "::slotted()" and similar arguments, a selector describes only one
    // element.
    public bool AllowsOnlyCompounds { get; set; }

    // Inside of ":has()", which cannot contain another one.
    public bool IsInsideHas { get; set; }

    // The last pseudo-element of the compound. Only some selectors can follow it.
    public CssPseudoElement? PrecedingPseudoElement { get; set; }

    // Inside of ":is()", ":where()", ":not()" and ":has()". The default namespace then does not
    // apply to a compound for the element itself, unless the compound has a type selector.
    public bool CanIgnoreDefaultNamespace { get; set; }

    public bool IgnoresDefaultNamespace { get; set; }
}
