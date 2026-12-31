using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Xunit;

namespace HyperText.Dom.Tests;

// Runs long random sequences of changes. After each step the links and the live ranges must be
// valid. At the end, the notices must lead back to the first tree. The order and the content of the
// results are compared with Chrome elsewhere.
public sealed class RandomChangeTests
{
    private const int SeedCount = 200;
    private const int StepCount = 150;
    private const int FirstNodeCount = 20;
    private const int RangeCount = 4;
    private const int OperationCount = 16;

    [Fact]
    public void EveryChangeIsReversible()
    {
        for (var seed = 0; seed < SeedCount; seed++)
        {
            var random = new Random(seed);
            var document = new Document();
            var nodes = CreateNodes(document, random);
            var ranges = Enumerable.Range(0, RangeCount).Select(_ => document.CreateRange()).ToList();
            var before = Describe(nodes);
            var recorder = new ChangeRecorder();
            document.AddObserver(recorder);
            var firstNodes = nodes.ToList();
            for (var step = 0; step < StepCount; step++)
            {
                Change(document, nodes, ranges, random);
                CheckLinks(nodes);
                foreach (var range in ranges)
                {
                    CheckRange(range, document);
                }
            }

            Assert.True(recorder.Count > 0);
            document.RemoveObserver(recorder);
            recorder.Reverse();
            CheckLinks(nodes);
            Assert.Equal(before, Describe(firstNodes));
        }
    }

    private static List<Node> CreateNodes(Document document, Random random)
    {
        var nodes = new List<Node> { document };
        for (var i = 0; i < FirstNodeCount; i++)
        {
            Node node = random.Next(3) == 0
                ? document.CreateText("text" + i)
                : document.CreateElement("p");
            nodes.Add(node);
            Attempt(() => ((ContainerNode)Choose(nodes, random, item => item is ContainerNode)).AppendChild(node));
        }

        return nodes;
    }

    private static void Change(Document document, List<Node> nodes, List<DomRange> ranges, Random random)
    {
        var node = Choose(nodes, random, item => item is not Document);
        var parent = (ContainerNode)Choose(nodes, random, item => item is ContainerNode);
        var element = (Element)Choose(nodes, random, item => item is Element);
        var range = ranges[random.Next(ranges.Count)];
        var text = new string('x', random.Next(5));
        switch (random.Next(OperationCount))
        {
            case 0:
            case 1:
            case 2:
                Attempt(() => parent.AppendChild(node));
                break;
            case 3:
            case 4:
                Attempt(() => parent.InsertBefore(node, parent.FirstChild));
                break;
            case 5:
                node.Remove();
                break;
            case 6:
                Attempt(() => node.ReplaceWith("new", Choose(nodes, random, item => item is not Document)));
                break;
            case 7:
                Attempt(() => element.After(node, "after"));
                break;
            case 8:
                element.SetAttribute("a" + random.Next(3), text);
                break;
            case 9:
                element.RemoveAttribute("a" + random.Next(3));
                break;
            case 10:
                if (node is Text data)
                {
                    data.ReplaceText(random.Next(data.Length + 1), random.Next(4), text);
                }

                break;
            case 11:
                if (node is Text split)
                {
                    nodes.Add(split.SplitText(random.Next(split.Length + 1)));
                }

                break;
            case 12:
                node.Normalize();
                break;
            case 13:
                Attempt(() => range.SetStart(node, random.Next(node.GetLength() + 1)));
                Attempt(() => range.SetEnd(element, random.Next(element.GetLength() + 1)));
                break;
            case 14:
                nodes.Add(range.ExtractContents());
                break;
            case 15:
                Attempt(() => range.InsertNode(document.CreateElement("i")));
                break;
            default:
                throw new InvalidOperationException("The operation is not defined.");
        }
    }

    private static Node Choose(List<Node> nodes, Random random, Func<Node, bool> isIncluded)
    {
        var candidates = nodes.Where(isIncluded).ToList();
        return candidates[random.Next(candidates.Count)];
    }

    // Many random changes are not possible. They must not have any effect then, except that a list
    // loses its old places.
    private static void Attempt(Action action)
    {
        try
        {
            action();
        }
        catch (DomException)
        {
        }
    }

    private static void CheckLinks(List<Node> nodes)
    {
        foreach (var node in nodes)
        {
            Node? previous = null;
            for (var child = node.FirstChild; child is not null; child = child.NextSibling)
            {
                Assert.Same(node, child.Parent);
                Assert.Same(previous, child.PreviousSibling);
                previous = child;
            }

            Assert.Same(previous, node.LastChild);
        }
    }

    private static void CheckRange(DomRange range, Document document)
    {
        Assert.InRange(range.Start.Offset, 0, range.Start.Node.GetLength());
        Assert.InRange(range.End.Offset, 0, range.End.Node.GetLength());
        Assert.Same(range.Start.Node.GetRoot(), range.End.Node.GetRoot());
        Assert.True(range.Start.CompareTo(range.End) <= 0);
        Assert.Same(document, range.Start.Node.Document);
    }

    private static string Describe(List<Node> nodes)
    {
        var text = new StringBuilder();
        foreach (var node in nodes)
        {
            text.AppendLine(TreeSample.Describe(node));
        }

        return text.ToString();
    }
}
