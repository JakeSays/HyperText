using System;
using System.Collections.Generic;
using HyperText.Dom.Elements;

namespace HyperText.Dom.Forms;

// Radio buttons that share a name, a form and a tree are a group, and only one of them can be on.
internal static class RadioGroups
{
    // Finds the button that is on. The result is null if none is.
    public static InputElement? FindChecked(InputElement button)
    {
        if (button.IsChecked)
        {
            return button;
        }

        foreach (var other in GetOthers(button))
        {
            if (other.IsChecked)
            {
                return other;
            }
        }

        return null;
    }

    public static bool AreInSameGroup(InputElement button, InputElement other)
    {
        var key = new RadioGroupKey(button);
        return button == other || (key.IsGroup && other.FieldKind is FieldKind.RadioButton && new RadioGroupKey(other).Equals(key));
    }

    // The buttons after a button in its group, or those before it, starting with the closest one.
    // After the last one, the first one follows.
    public static List<InputElement> FindNeighbors(InputElement button, bool isForward)
    {
        var after = new List<InputElement>();
        var before = new List<InputElement>();
        foreach (var other in GetOthers(button))
        {
            var isBefore = other.ComparePosition(button).HasFlag(TreePositions.Following);
            if (isBefore)
            {
                before.Add(other);
            }
            else
            {
                after.Add(other);
            }
        }

        after.AddRange(before);
        if (!isForward)
        {
            after.Reverse();
        }

        return after;
    }

    // The attribute of a single button makes the choice necessary for the whole group.
    public static bool IsRequired(InputElement button)
    {
        if (button.IsRequired)
        {
            return true;
        }

        foreach (var other in GetOthers(button))
        {
            if (other.IsRequired)
            {
                return true;
            }
        }

        return false;
    }

    // Call this after a button went on or joined another group.
    public static void SeparateIfNecessary(InputElement button)
    {
        if (button.FieldKind is not FieldKind.RadioButton || !button.IsChecked)
        {
            return;
        }

        foreach (var other in GetOthers(button))
        {
            if (other.IsChecked)
            {
                other.Uncheck();
            }
        }
    }

    // A new button that is on turns off the others.
    public static void UpdateAfterInsertion(ReadOnlySpan<Node> nodes)
    {
        var buttons = new List<InputElement>();
        foreach (var node in nodes)
        {
            foreach (var item in new NodesWithShadows(node))
            {
                if (item is InputElement { FieldKind: FieldKind.RadioButton, IsChecked: true } button)
                {
                    buttons.Add(button);
                }
            }
        }

        if (buttons.Count > 0)
        {
            Separate(buttons);
        }
    }

    // Of the buttons in a group, the last one of the list stays on. One pass over each tree is
    // enough for all groups.
    public static void Separate(List<InputElement> buttons)
    {
        var winners = new Dictionary<RadioGroupKey, InputElement>();
        var roots = new HashSet<Node>();
        foreach (var button in buttons)
        {
            var key = new RadioGroupKey(button);
            if (key.IsGroup)
            {
                winners[key] = button;
                roots.Add(key.Root);
            }
        }

        foreach (var root in roots)
        {
            for (var node = root; node is not null; node = node.GetNext(root))
            {
                if (node is InputElement { FieldKind: FieldKind.RadioButton, IsChecked: true } button
                    && winners.TryGetValue(new RadioGroupKey(button), out var winner)
                    && winner != button)
                {
                    button.Uncheck();
                }
            }
        }
    }

    private static IEnumerable<InputElement> GetOthers(InputElement button)
    {
        var key = new RadioGroupKey(button);
        if (!key.IsGroup)
        {
            yield break;
        }

        for (var node = key.Root; node is not null; node = node.GetNext(key.Root))
        {
            if (node != button && node is InputElement { FieldKind: FieldKind.RadioButton } other && new RadioGroupKey(other).Equals(key))
            {
                yield return other;
            }
        }
    }
}
