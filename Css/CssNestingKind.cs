// Copyright 2023 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

namespace HyperText.Css;

// The kind of rule that contains a rule or a selector. The order matters: a selector for a nested rule is also one for a
// scope.
internal enum CssNestingKind : byte
{
    None,

    // Inside of "@scope". A selector then relates to the element that starts the scope.
    Scope,

    // Inside of another style rule. The selector "&" then stands for the elements of that rule.
    Rule,

    // Inside of "@function", which can only contain declarations and conditions.
    Function,
}
