using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Css.Selectors;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Style.Cascade;
using HyperText.Style.Rules;

namespace HyperText.Style.Selectors;

// Decides whether a selector matches an element. One object serves one document, and remembers
// positions of siblings until the document changes.
internal sealed partial class SelectorMatcher
{
    // How many elements ":has()" can visit for one document before it stops matching.
    public const int DefaultMaximumVisitCount = 10_000_000;

    private readonly Document _document;
    private readonly ElementStates _states;
    private readonly int _maximumVisitCount;
    private readonly bool _recordsDependencies;
    private readonly Dictionary<ContainerNode, SiblingPositions> _positions = [];
    private long _changeCount;
    private int _visitCount;

    // Whether the matcher currently searches for elements of ":has()"
    private bool _isInRelative;

    // The language that the head of the document defines, and the number of changes until then
    private string? _documentLanguage;
    private long _languageChangeCount = -1;

    // The part of a scroll bar that the matcher currently checks, or null. In that case, a selector
    // such as "::-webkit-scrollbar" also matches.
    private ScrollbarState? _scrollbar;
    private ScrollbarPart _scrollbarPart;

    // The scroll button or mark that the matcher currently checks, or null
    private ScrollControl? _control;

    // The element before the actual one while the matcher checks it for a selector such as
    // "h1 + p", or null
    private Element? _neighbor;

    // Old pages ignore the case of IDs and classes.
    private bool IgnoresCase => _document.Mode is DocumentMode.Quirks;

    private bool IsHtmlDocument => _document.Format is DocumentFormat.Html;

    // The last argument is true if the results become the styles of the elements, so that a later
    // change of an element can affect those beside it.
    public SelectorMatcher(
        Document document,
        ElementStates states,
        int maximumVisitCount = DefaultMaximumVisitCount,
        bool recordsDependencies = false)
    {
        _document = document;
        _states = states;
        _maximumVisitCount = maximumVisitCount;
        _recordsDependencies = recordsDependencies;
    }

    // Decides which scroll bar the next selectors relate to, or removes it again.
    public void ChangeScrollbar(ScrollbarState? scrollbar, ScrollbarPart part)
    {
        _scrollbar = scrollbar;
        _scrollbarPart = part;
    }

    // Decides which scroll button or mark the next selectors relate to, or removes it again.
    // Selectors for them only match while there is one.
    public void ChangeControl(ScrollControl? control)
    {
        _control = control;
    }

    public bool Matches(CssSelectorList selectors, Element element, SelectorContext context)
    {
        foreach (var selector in selectors.Selectors)
        {
            if (Matches(selector, element, context))
            {
                return true;
            }
        }

        return false;
    }

    public bool Matches(CssSelector selector, Element element, SelectorContext context)
    {
        return Matches(selector, element, context, false, null);
    }

    // The same for a selector such as "p::before". The pseudo-element belongs to the element.
    public bool MatchesWithPseudoElement(CssSelector selector, Element element, SelectorContext context)
    {
        return Matches(selector, element, context, true, null);
    }

    // Checks the parts of a compound that depend only on the name and the attributes of the
    // element.
    public bool MatchesFixedParts(CssCompoundSelector compound, Element element)
    {
        foreach (var selector in compound.Selectors)
        {
            var isMatch = selector switch
            {
                CssTypeSelector type => MatchesType(type, element),
                CssClassSelector className => MatchesClass(className.ClassName, element),
                CssIdSelector id => MatchesId(id.Id, element),
                CssAttributeSelector attribute => MatchesAttribute(attribute, element),
                CssPseudoClassSelector { PseudoClass: CssPseudoClass.Is or CssPseudoClass.Where, Selectors: { } arguments } => MatchesAnyFixedParts(arguments, element),
                CssInvalidSelector => false,
                _ => true,
            };
            if (!isMatch)
            {
                return false;
            }
        }

        return true;
    }

    // One of the selectors has to match, and its last compound relates to the element.
    private bool MatchesAnyFixedParts(CssSelectorList selectors, Element element)
    {
        foreach (var selector in selectors.Selectors)
        {
            if (MatchesFixedParts(selector.Compounds[0], element))
            {
                return true;
            }
        }

        return false;
    }

    // The number of steps from the element to the root of the closest scope in which the rule
    // applies. A rule outside scopes is infinitely far away. The result is null if the rule does
    // not apply.
    public int? FindScopeDistance(StyleRule rule, Element element)
    {
        if (rule.Scope is null)
        {
            return Matches(rule.Selector, element, rule.Context, true, null)
                ? MatchedBlock.NoScope
                : null;
        }

        var distance = 0;
        for (var root = element; root is not null; root = FindParent(root, rule.Context))
        {
            var isMatch = IsScopeRoot(rule.Scope, root)
                && !IsBehindScopeEnd(rule.Scope, element, root)
                && Matches(rule.Selector, element, rule.Context.WithScope(root), true, null);
            if (isMatch)
            {
                return distance;
            }

            distance++;
        }

        return null;
    }

    private bool IsScopeRoot(StyleScope scope, Element root)
    {
        if (scope.Outer is null)
        {
            return MatchesScopeStart(scope, root, scope.Context);
        }

        // The root also has to be inside the outer scope, and ":scope" stands for that one here.
        for (var outerRoot = root; outerRoot is not null; outerRoot = FindParent(outerRoot, scope.Context))
        {
            var isMatch = IsScopeRoot(scope.Outer, outerRoot)
                && !IsBehindScopeEnd(scope.Outer, root, outerRoot)
                && MatchesScopeStart(scope, root, scope.Context.WithScope(outerRoot));
            if (isMatch)
            {
                return true;
            }
        }

        return false;
    }

    private bool MatchesScopeStart(StyleScope scope, Element root, SelectorContext context)
    {
        return scope.Start is null
            ? root == scope.OwnerParent
            : Matches(scope.Start, root, context);
    }

    private bool IsBehindScopeEnd(StyleScope scope, Element element, Element root)
    {
        if (scope.End is null)
        {
            return false;
        }

        var context = scope.Context.WithScope(root);
        for (var current = element; current is not null; current = FindParent(current, context))
        {
            if (Matches(scope.End, current, context))
            {
                return true;
            }

            if (current == root)
            {
                break;
            }
        }

        return false;
    }

    // The compounds are checked from right to left. A descendant or sibling combinator can fit
    // several elements, so the search continues with the next one if the rest does not match. Only
    // the latest of each kind matters: an ancestor that is further away cannot have more ancestors
    // itself.
    //
    // The anchor is the element with ":has()", which the leftmost compound relates to.
    private bool Matches(CssSelector selector, Element element, SelectorContext context, bool allowsPseudoElement, Element? anchor)
    {
        var compounds = selector.Compounds;
        if (!MatchesCompound(compounds[0], element, context, allowsPseudoElement))
        {
            return false;
        }

        var index = 0;
        var current = element;
        var ancestorIndex = -1;
        Element? ancestor = null;
        var siblingIndex = -1;
        Element? sibling = null;
        while (true)
        {
            var combinator = compounds[index].Combinator;
            if (combinator is CssCombinator.None)
            {
                return true;
            }

            Element? next;
            switch (combinator)
            {
                case CssCombinator.Descendant:
                    next = FindParent(current, context);
                    while (next is not null && !MatchesAt(index + 1, next))
                    {
                        next = FindParent(next, context);
                    }

                    if (next is null)
                    {
                        return false;
                    }

                    ancestorIndex = index;
                    ancestor = next;
                    siblingIndex = -1;
                    break;
                case CssCombinator.Child:
                    next = FindParent(current, context);
                    break;
                case CssCombinator.NextSibling:
                    var isNeighbor = index > 0 && compounds[index - 1].Combinator is CssCombinator.NextSibling;
                    var dependency = isNeighbor
                        ? SiblingDependencies.Siblings
                        : SiblingDependencies.Previous;
                    RecordDependency(current, dependency);
                    next = FindPreviousSibling(current, context);
                    break;
                case CssCombinator.SubsequentSibling:
                    RecordDependency(current, SiblingDependencies.Siblings);
                    next = FindPreviousSibling(current, context);
                    while (next is not null && !MatchesAt(index + 1, next))
                    {
                        next = next.PreviousElementSibling;
                    }

                    siblingIndex = next is null
                        ? -1
                        : index;
                    sibling = next;
                    break;
                case CssCombinator.InnerElement:
                    next = current;
                    break;
                case CssCombinator.SlottedElement:
                    next = FindSlot(current, context.Tree);
                    break;
                case CssCombinator.Part:
                    next = FindHost(current, context.Tree);
                    break;
                case CssCombinator.None:
                default:
                    throw new InvalidOperationException("The combinator is not defined.");
            }

            if (next is not null && MatchesAt(index + 1, next))
            {
                if (index + 1 == compounds.Length)
                {
                    return true;
                }

                current = next;
                index++;
                continue;
            }

            // Another sibling, and then another ancestor, can still match.
            if (siblingIndex >= 0)
            {
                sibling = sibling!.PreviousElementSibling;
                while (sibling is not null && !MatchesAt(siblingIndex + 1, sibling))
                {
                    sibling = sibling.PreviousElementSibling;
                }

                if (sibling is not null)
                {
                    index = siblingIndex + 1;
                    current = sibling;
                    if (index == compounds.Length)
                    {
                        return true;
                    }

                    continue;
                }

                siblingIndex = -1;
            }

            if (ancestorIndex < 0)
            {
                return false;
            }

            ancestor = FindParent(ancestor!, context);
            while (ancestor is not null && !MatchesAt(ancestorIndex + 1, ancestor))
            {
                ancestor = FindParent(ancestor, context);
            }

            if (ancestor is null)
            {
                return false;
            }

            index = ancestorIndex + 1;
            current = ancestor;
            if (index == compounds.Length)
            {
                return true;
            }
        }

        // Behind the leftmost compound, only the anchor matches.
        bool MatchesAt(int compoundIndex, Element candidate)
        {
            if (compoundIndex == compounds.Length)
            {
                return candidate == anchor;
            }

            var outerNeighbor = _neighbor;
            if (compounds[compoundIndex - 1].Combinator is CssCombinator.NextSibling)
            {
                _neighbor = candidate;
            }

            var isMatch = MatchesCompound(compounds[compoundIndex], candidate, context, false);
            _neighbor = outerNeighbor;
            return isMatch;
        }
    }

    // Stores with the style of the parent that the result for the element depends on the elements
    // beside it. This happens before the comparison, because a result of false can change, too.
    private void RecordDependency(Element element, SiblingDependencies dependency)
    {
        // The engine has another way to handle ":has()".
        if (!_recordsDependencies || _isInRelative)
        {
            return;
        }

        if (FindParentStyle(element.Parent) is { } style)
        {
            // What a neighbor depends on is farther away from the actual element.
            style.ChildDependencies |= element == _neighbor
                ? SiblingDependencies.Siblings
                : dependency;
        }
    }

    // The style with the dependencies of all children of a node. The top elements of a shadow tree
    // share it with the other children of the host.
    public static ElementStyle? FindParentStyle(ContainerNode? parent)
    {
        var element = parent is ShadowRoot root
            ? root.Host
            : parent as Element;
        return element?.RenderingData as ElementStyle;
    }

    // In a shadow tree, the host is above the top elements. The elements around the host are not
    // visible there.
    private static Element? FindParent(Element element, SelectorContext context)
    {
        if (IsHost(element, context))
        {
            return null;
        }

        return element.Parent switch
        {
            Element parent => parent,
            ShadowRoot root when root == context.Tree => root.Host,
            _ => null,
        };
    }

    private static Element? FindPreviousSibling(Element element, SelectorContext context)
    {
        return IsHost(element, context)
            ? null
            : element.PreviousElementSibling;
    }

    // The slot of a certain tree that displays the element. A slot can be inside another host
    // and be displayed there again.
    private static SlotElement? FindSlot(Element element, ContainerNode? tree)
    {
        var slot = element.AssignedSlot;
        while (slot is not null && slot.GetRoot() != tree)
        {
            slot = slot.AssignedSlot;
        }

        return slot;
    }

    // The element of a certain tree that the other one is inside, through one or more shadow
    // trees.
    private static Element? FindHost(Element element, ContainerNode? tree)
    {
        var host = (element.GetRoot() as ShadowRoot)?.Host;
        while (host is not null && host.GetRoot() != tree)
        {
            host = (host.GetRoot() as ShadowRoot)?.Host;
        }

        return host;
    }

    private bool MatchesCompound(CssCompoundSelector compound, Element element, SelectorContext context, bool allowsPseudoElement)
    {
        if (IsHost(element, context))
        {
            return MatchesHost(compound, element, context, allowsPseudoElement) is true;
        }

        var isScrollbar = false;
        var isControl = false;
        string? fieldPart = null;
        foreach (var selector in compound.Selectors)
        {
            var isMatch = selector switch
            {
                CssPseudoClassSelector state when isScrollbar => MatchesScrollbar(state),
                CssPseudoClassSelector state when isControl => MatchesControl(state),
                CssPseudoClassSelector state when fieldPart is not null => MatchesFieldPart(state, element, fieldPart),
                CssTypeSelector type => MatchesType(type, element),
                CssClassSelector className => MatchesClass(className.ClassName, element),
                CssIdSelector id => MatchesId(id.Id, element),
                CssAttributeSelector attribute => MatchesAttribute(attribute, element),
                CssPseudoClassSelector pseudoClass => MatchesPseudoClass(pseudoClass, element, context),
                CssPseudoElementSelector pseudoElement => allowsPseudoElement && MatchesPseudoElement(pseudoElement, element, context),
                CssNestingSelector => MatchesParentRule(element, context),
                CssInvalidSelector => false,
                _ => throw new InvalidOperationException($"The selector '{selector}' is not supported."),
            };
            if (!isMatch)
            {
                return false;
            }

            if (selector is CssPseudoElementSelector { PseudoElement: var part, Name: var name })
            {
                isScrollbar |= IsScrollbar(part);
                isControl |= ScrollControl.IsControl(part);
                if (part is CssPseudoElement.InnerElement or CssPseudoElement.FileSelectorButton)
                {
                    fieldPart = FieldPartNames.Normalize(name);
                }
            }
        }

        return true;
    }

    // Whether the pseudo-classes after a pseudo-element are about a scroll bar, and not about the
    // element.
    private bool IsScrollbar(CssPseudoElement pseudoElement)
    {
        return pseudoElement switch
        {
            CssPseudoElement.Resizer or CssPseudoElement.ScrollbarCorner => true,
            CssPseudoElement.Scrollbar or CssPseudoElement.ScrollbarButton or CssPseudoElement.ScrollbarThumb or CssPseudoElement.ScrollbarTrack
                or CssPseudoElement.ScrollbarTrackPiece => _scrollbar is not null,
            _ => false,
        };
    }

    private bool MatchesScrollbar(CssPseudoClassSelector selector)
    {
        if (selector is not { PseudoClass: CssPseudoClass.Not, Selectors: { } excluded })
        {
            return _scrollbar?.Matches(selector.PseudoClass, _scrollbarPart) is true;
        }

        foreach (var other in excluded.Selectors)
        {
            var isMatch = other.Compounds is [{ Selectors: var states }]
                && states.All(state => state is CssPseudoClassSelector pseudoClass && MatchesScrollbar(pseudoClass));
            if (isMatch)
            {
                return false;
            }
        }

        return true;
    }

    // The same for a scroll button or mark
    private bool MatchesControl(CssPseudoClassSelector selector)
    {
        return HasArguments(selector)
            ? MatchesArguments(selector, MatchesControl)
            : _control?.Matches(selector.PseudoClass) is true;
    }

    // The same for a part of a form field, such as the button of a slider
    private bool MatchesFieldPart(CssPseudoClassSelector selector, Element element, string part)
    {
        if (HasArguments(selector))
        {
            return MatchesArguments(selector, argument => MatchesFieldPart(argument, element, part));
        }

        return selector.PseudoClass switch
        {
            CssPseudoClass.Hover => _states.IsHovered(element, part),
            CssPseudoClass.Active => _states.IsActive(element, part),

            // In most fields, only the field itself has the focus.
            CssPseudoClass.Focus or CssPseudoClass.FocusVisible or CssPseudoClass.FocusWithin =>
                _document.HasFocus && _states.FocusedFieldPart is { } focusedPart && focusedPart.Element == element && focusedPart.Name == part,

            // The style engine only uses such a rule if the theme draws the field.
            CssPseudoClass.InThemedField => true,
            _ => false,
        };
    }

    private static bool HasArguments(CssPseudoClassSelector selector)
    {
        return selector.PseudoClass is CssPseudoClass.Not or CssPseudoClass.Is or CssPseudoClass.Where;
    }

    // Behind a pseudo-element, only other pseudo-classes are possible in the arguments of ":not()"
    // and similar ones.
    private static bool MatchesArguments(CssPseudoClassSelector selector, Func<CssPseudoClassSelector, bool> matchesState)
    {
        var matchesAny = false;
        foreach (var argument in selector.Selectors?.Selectors ?? [])
        {
            matchesAny |= argument.Compounds is [{ Selectors: var states }]
                && states.All(state => state is CssPseudoClassSelector pseudoClass && matchesState(pseudoClass));
        }

        return matchesAny != selector.PseudoClass is CssPseudoClass.Not;
    }

    private bool MatchesType(CssTypeSelector selector, Element element)
    {
        if (selector.Namespace is not null && selector.Namespace != (element.Name.NamespaceUri ?? ""))
        {
            return false;
        }

        // The parser turns the name into lower case for an HTML document, but elements such as
        // "foreignObject" exist there too.
        return selector.LocalName is null
            || selector.LocalName == element.Name.LocalName
            || (IsHtmlDocument && element is not HtmlElement && AsciiLetters.AreEqualIgnoringCase(selector.LocalName, element.Name.LocalName));
    }

    private bool MatchesId(string id, Element element)
    {
        return element.Attributes.Id is { } actualId && AreEqual(actualId, id, IgnoresCase);
    }

    private bool MatchesClass(string name, Element element)
    {
        foreach (var className in element.Attributes.Classes)
        {
            if (AreEqual(className, name, IgnoresCase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool AreEqual(string first, string second, bool ignoresCase)
    {
        return ignoresCase
            ? AsciiLetters.AreEqualIgnoringCase(first, second)
            : first == second;
    }

    private bool MatchesAttribute(CssAttributeSelector selector, Element element)
    {
        // The parser turned the selector into lower case. In HTML documents, SVG elements still
        // have attributes such as "viewBox".
        var ignoresNameCase = IsHtmlDocument && element is not HtmlElement;
        foreach (var attribute in element.Attributes.Entries)
        {
            var isAttribute = (selector.Namespace is null || selector.Namespace == (attribute.Name.NamespaceUri ?? ""))
                && AreEqual(attribute.Name.LocalName, selector.LocalName, ignoresNameCase);
            if (isAttribute && MatchesValue(selector, attribute, element))
            {
                return true;
            }
        }

        return false;
    }

    private bool MatchesValue(CssAttributeSelector selector, ElementAttribute attribute, Element element)
    {
        var ignoresCase = selector.IgnoresCase
            || (IsHtmlDocument && element is HtmlElement && CaselessAttributes.Contains(attribute.Name.Attribute));
        var comparison = ignoresCase
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        var actual = attribute.Value;
        var expected = selector.Value;
        return selector.Match switch
        {
            CssAttributeMatch.Exists => true,
            CssAttributeMatch.Equal => actual.Equals(expected, comparison),
            CssAttributeMatch.Word => ContainsWord(actual, expected, comparison),
            CssAttributeMatch.Hyphen => actual.StartsWith(expected, comparison) && (actual.Length == expected.Length || actual[expected.Length] is '-'),
            CssAttributeMatch.Start => expected.Length > 0 && actual.StartsWith(expected, comparison),
            CssAttributeMatch.End => expected.Length > 0 && actual.EndsWith(expected, comparison),
            CssAttributeMatch.Substring => expected.Length > 0 && actual.Contains(expected, comparison),
            _ => throw new InvalidOperationException("The comparison is not defined."),
        };
    }

    private static bool ContainsWord(string text, string word, StringComparison comparison)
    {
        if (word.Length == 0 || word.AsSpan().ContainsAny(AsciiWhiteSpace.Characters))
        {
            return false;
        }

        foreach (var range in text.AsSpan().SplitAny(AsciiWhiteSpace.Characters))
        {
            if (text.AsSpan(range).Equals(word, comparison))
            {
                return true;
            }
        }

        return false;
    }

    // The other pseudo-elements belong to the element, so there is nothing to check.
    private bool MatchesPseudoElement(CssPseudoElementSelector selector, Element element, SelectorContext context)
    {
        return selector.PseudoElement switch
        {
            CssPseudoElement.Slotted => selector.Selectors is { } argument && Matches(argument, element, new SelectorContext(element.GetRoot() as ContainerNode)),
            CssPseudoElement.Part => HasParts(element, selector.Arguments, context.Tree),
            CssPseudoElement.ScrollButton or CssPseudoElement.ScrollMarker or CssPseudoElement.ScrollMarkerGroup => _control?.Matches(selector) is true,
            _ => true,
        };
    }

    // The attribute "exportparts" makes a part visible in the next outer tree, optionally with
    // another name.
    private static bool HasParts(Element element, ImmutableArray<string> names, ContainerNode? tree)
    {
        var parts = new HashSet<string>(StringComparer.Ordinal);
        foreach (var part in element.PartList)
        {
            parts.Add(part);
        }

        var host = (element.GetRoot() as ShadowRoot)?.Host;
        while (host is not null && host.GetRoot() != tree && parts.Count > 0)
        {
            parts = ExportParts(parts, host.GetAttribute(HtmlAttribute.Exportparts) ?? "");
            host = (host.GetRoot() as ShadowRoot)?.Host;
        }

        foreach (var name in names)
        {
            if (host is null || !parts.Contains(name))
            {
                return false;
            }
        }

        return true;
    }

    // The text is a list such as "title, body: text".
    private static HashSet<string> ExportParts(HashSet<string> parts, string mapping)
    {
        var output = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in mapping.Split(','))
        {
            var separator = entry.IndexOf(':');
            var innerText = separator < 0
                ? entry
                : entry[..separator];
            var inner = AsciiWhiteSpace.Trim(innerText);
            if (parts.Contains(inner))
            {
                output.Add(AsciiWhiteSpace.Trim(entry[(separator + 1)..]));
            }
        }

        return output;
    }

    // Outside a style rule, "&" is the same as ":scope".
    private bool MatchesParentRule(Element element, SelectorContext context)
    {
        return context is { Parents: { } parents, Outer: { } outer }
            ? Matches(parents, element, outer)
            : IsScope(element, context);
    }

    private static bool IsScope(Element element, SelectorContext context)
    {
        if (context.Scope is not null)
        {
            return element == context.Scope;
        }

        return context.Tree is ShadowRoot root
            ? element == root.Host
            : element.Parent is Document;
    }
}
