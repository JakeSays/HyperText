// Copyright 2009 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace HyperText.Editing.Fields;

// Finds an option by its first letters while the user types them.
internal sealed class TypeAhead
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(1);

    private string _text = "";
    private string _repeatedLetter = "";
    private long _lastTime;

    // Whether the next letter continues the last ones.
    public bool IsActive => _text.Length > 0 && Stopwatch.GetElapsedTime(_lastTime) <= Timeout;

    // The number of the option that fits, or null. The search starts after the current option,
    // which is -1 if there is none.
    public int? Find(string typedText, List<string> options, int current)
    {
        if (!IsActive)
        {
            Reset();
        }

        _lastTime = Stopwatch.GetTimestamp();
        _text += typedText;
        if (options.Count == 0)
        {
            return null;
        }

        var prefix = _text;
        var offset = 1;
        if (typedText == _repeatedLetter)
        {
            // The user probably looks for all options with this letter, one after the other.
            prefix = typedText;
        }
        else if (_text.Length > typedText.Length)
        {
            // The current option can already be the right one.
            _repeatedLetter = "";
            offset = 0;
        }
        else
        {
            _repeatedLetter = typedText;
        }

        var start = int.Max(current, 0) + offset;
        for (var i = 0; i < options.Count; i++)
        {
            var index = (start + i) % options.Count;
            if (options[index].TrimStart().StartsWith(prefix, StringComparison.CurrentCultureIgnoreCase))
            {
                return index;
            }
        }

        return null;
    }

    public void Reset()
    {
        _text = "";
        _repeatedLetter = "";
    }
}
