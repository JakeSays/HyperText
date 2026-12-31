// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Dom;

namespace HyperText.Layout.Positions;

// Some characters of a node, and the characters of the layout that they result in.
internal struct TextMapUnit
{
    public TextMapKind Kind { get; set; }

    // A text, or an element that does not contain text, such as an image. The latter counts as a
    // single character.
    public Node Node { get; }

    public int NodeStart { get; set; }

    public int NodeEnd { get; set; }

    public int TextStart { get; set; }

    public int TextEnd { get; set; }

    public TextMapUnit(TextMapKind kind, Node node, int nodeStart, int nodeEnd, int textStart, int textEnd)
    {
        Kind = kind;
        Node = node;
        NodeStart = nodeStart;
        NodeEnd = nodeEnd;
        TextStart = textStart;
        TextEnd = textEnd;
    }

    public readonly int GetTextOffset(int nodeOffset)
    {
        switch (Kind)
        {
            case TextMapKind.Identity:
                return TextStart + nodeOffset - NodeStart;
            case TextMapKind.Collapsed:
                return TextStart;
            case TextMapKind.Variable:
                return nodeOffset == NodeEnd
                    ? TextEnd
                    : TextStart;
            default:
                throw new InvalidOperationException($"The kind {Kind} is not defined.");
        }
    }

    public readonly int GetNodeOffset(int textOffset)
    {
        switch (Kind)
        {
            case TextMapKind.Identity:
                return NodeStart + textOffset - TextStart;
            case TextMapKind.Collapsed:
                return NodeStart;
            case TextMapKind.Variable:
                return textOffset == TextEnd
                    ? NodeEnd
                    : NodeStart;
            default:
                throw new InvalidOperationException($"The kind {Kind} is not defined.");
        }
    }

    // Whether the next unit continues this one, so both can become a single one.
    public readonly bool CanJoin(TextMapUnit next)
    {
        return Kind == next.Kind
            && Kind is not TextMapKind.Variable
            && Node == next.Node
            && NodeEnd == next.NodeStart
            && TextEnd == next.TextStart;
    }
}
