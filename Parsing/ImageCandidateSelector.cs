/*
 * Copyright (C) 2013 Apple Inc. All rights reserved.
 * Copyright (C) 2013 Google Inc. All rights reserved.
 *
 * Redistribution and use in source and binary forms, with or without
 * modification, are permitted provided that the following conditions are
 * met:
 *
 *     * Redistributions of source code must retain the above copyright
 * notice, this list of conditions and the following disclaimer.
 *     * Redistributions in binary form must reproduce the above
 * copyright notice, this list of conditions and the following disclaimer
 * in the documentation and/or other materials provided with the
 * distribution.
 *     * Neither the name of Google Inc. nor the names of its
 * contributors may be used to endorse or promote products derived from
 * this software without specific prior written permission.
 *
 * THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS
 * "AS IS" AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT
 * LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR
 * A PARTICULAR PURPOSE ARE DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT
 * OWNER OR CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL,
 * SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT
 * LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE,
 * DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY
 * THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT
 * (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
 * OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
 */
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Linq;
using HyperText.Dom;

namespace HyperText.Parsing;

// Picks the image that fits the screen best from the "srcset" and "src" attributes of an element.
internal sealed class ImageCandidateSelector
{
    private const string DataScheme = "data:";

    private readonly float _deviceScaleFactor;

    // Whether an image is already in memory.
    private readonly Predicate<string> _isLoaded;

    public ImageCandidateSelector(float deviceScaleFactor, Predicate<string> isLoaded)
    {
        _deviceScaleFactor = deviceScaleFactor;
        _isLoaded = isLoaded;
    }

    // The result is null if both attributes are missing or empty.
    public ImageCandidate? Select(string? source, string? sourceSet, in ImageBox box)
    {
        var candidates = SourceSetParser.Parse(sourceSet);

        // The "src" attribute is one more candidate, but it lacks a width, so it does not compare
        // to others that have one.
        var usesWidths = candidates.Any(candidate => candidate.Width is not null);
        var choices = new List<ImageCandidate>(candidates.Length + 1);
        foreach (var candidate in candidates)
        {
            choices.Add(Normalize(candidate, box));
        }

        if (!string.IsNullOrEmpty(source) && !usesWidths)
        {
            choices.Add(new ImageCandidate(source, null, null, 1));
        }

        // The first one of several with the same density counts.
        var sortedChoices = choices.DistinctBy(choice => choice.Density).OrderBy(choice => choice.Density).ToList();
        if (sortedChoices.Count == 0)
        {
            return null;
        }

        var winner = sortedChoices.FindIndex(choice => choice.Density >= _deviceScaleFactor);
        if (winner < 0)
        {
            return sortedChoices[^1];
        }

        // A sharper image that is already in memory saves a download.
        var loaded = sortedChoices.FindLastIndex(choice => IsAvailable(choice.Url));
        return sortedChoices[Math.Max(winner, loaded)];
    }

    private static ImageCandidate Normalize(ImageCandidate candidate, in ImageBox box)
    {
        var density = candidate.Width is { } width
            ? width / box.GetDisplayedWidth(candidate)
            : candidate.Density ?? 1;
        return new ImageCandidate(candidate.Url, candidate.Width, candidate.Height, density);
    }

    private bool IsAvailable(string url)
    {
        var trimmedUrl = AsciiWhiteSpace.TrimStart(url);
        return trimmedUrl.StartsWith(DataScheme, StringComparison.OrdinalIgnoreCase) || _isLoaded(url);
    }
}
