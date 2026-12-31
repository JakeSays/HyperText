// Copyright 2026 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Dom.Elements;

namespace HyperText.Parsing;

// The effect of a template with a "for" attribute. Its content does not stay in the template. It
// goes to the marker that has the same name, such as <?marker name="a">, or replaces everything
// between <?start name="a"> and <?end>.
internal sealed class TemplatePatch
{
    private const string MarkerTarget = "marker";
    private const string StartTarget = "start";
    private const string EndTarget = "end";
    private const string NameAttribute = "name";

    private readonly TemplateElement _template;
    private readonly ProcessingInstruction _startMarker;

    // The same as the start for a single marker, and null if the end is missing.
    private readonly ProcessingInstruction? _endMarker;

    private TemplatePatch(TemplateElement template, ProcessingInstruction startMarker, ProcessingInstruction? endMarker)
    {
        _template = template;
        _startMarker = startMarker;
        _endMarker = endMarker;
    }

    // Returns the name if a template can refer to the instruction.
    public static string? GetMarkerName(ProcessingInstruction instruction)
    {
        return instruction.Target is MarkerTarget or StartTarget
            ? instruction.GetAttribute(NameAttribute)
            : null;
    }

    // Looks for the marker and removes the old content. The result is null if the marker is
    // missing, and the template is an ordinary one then.
    public static TemplatePatch? Create(TemplateElement template, string name, ContainerNode parent)
    {
        // Only markers near the template count: those inside of its parent, or anywhere in the
        // document for a template directly in the body.
        var scope = parent == parent.Document.Body
            ? parent.Document.DocumentElement!
            : parent;
        if (FindMarker(scope, name) is not { Parent: { } target } marker)
        {
            return null;
        }

        var end = marker.Target is MarkerTarget
            ? marker
            : RemoveOldContent(marker);
        template.ParserTarget = target;
        template.ParserTargetEnd = end;
        return new TemplatePatch(template, marker, end);
    }

    // Has to be called at the end of the template.
    public void Finish()
    {
        _startMarker.Parent?.RemoveChildUnchecked(_startMarker);
        _endMarker?.Parent?.RemoveChildUnchecked(_endMarker);
        _template.ParserTarget = null;
        _template.ParserTargetEnd = null;
    }

    private static ProcessingInstruction? FindMarker(ContainerNode scope, string name)
    {
        foreach (var node in scope.Descendants)
        {
            if (node is ProcessingInstruction instruction && GetMarkerName(instruction) == name)
            {
                return instruction;
            }
        }

        return null;
    }

    // Returns the matching end marker. If it is missing, all siblings after the start are old
    // content.
    private static ProcessingInstruction? RemoveOldContent(ProcessingInstruction start)
    {
        var oldNodes = new List<Node>();
        ProcessingInstruction? end = null;
        var depth = 0;
        for (var node = start.NextSibling; node is not null; node = node.NextSibling)
        {
            if (node is ProcessingInstruction { Target: StartTarget })
            {
                depth++;
            }
            else if (node is ProcessingInstruction { Target: EndTarget } instruction)
            {
                if (depth == 0)
                {
                    end = instruction;
                    break;
                }

                depth--;
            }

            oldNodes.Add(node);
        }

        foreach (var node in oldNodes)
        {
            node.Parent?.RemoveChildUnchecked(node);
        }

        return end;
    }
}
