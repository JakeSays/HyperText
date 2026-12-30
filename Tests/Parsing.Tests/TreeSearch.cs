using System.Collections.Generic;
using HyperText.Dom;

namespace HyperText.Parsing.Tests;

internal static class TreeSearch
{
    public static List<Element> FindAll(ContainerNode root, HtmlTag tag)
    {
        var elements = new List<Element>();
        foreach (var node in root.Descendants)
        {
            if (node is Element element && element.Tag == tag)
            {
                elements.Add(element);
            }
        }

        return elements;
    }

    public static int CountNodes(ContainerNode root)
    {
        var count = 0;
        foreach (var node in root.Descendants)
        {
            count++;
        }

        return count;
    }
}
