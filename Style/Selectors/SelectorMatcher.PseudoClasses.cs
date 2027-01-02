using System.Collections.Immutable;
using HyperText.Css.Selectors;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using HyperText.Dom.Svg;
using HyperText.Style.Rules;

namespace HyperText.Style.Selectors;

// The states and positions of elements.
internal sealed partial class SelectorMatcher
{
    public static bool IsLink(Element element)
    {
        return element switch
        {
            HyperlinkElement link => link.HasAttribute(HtmlAttribute.Href),
            SvgAnchorElement { HasActivationBehavior: true } => true,
            _ => false,
        };
    }

    public bool IsActive(Element element)
    {
        return _states.IsActive(element);
    }

    private bool MatchesPseudoClass(CssPseudoClassSelector selector, Element element, SelectorContext context)
    {
        switch (selector.PseudoClass)
        {
            case CssPseudoClass.Is:
            case CssPseudoClass.Where:
            case CssPseudoClass.Any:
                return selector.Selectors is { } alternatives && Matches(alternatives, element, context);
            case CssPseudoClass.Not:
                return selector.Selectors is { } excluded && !Matches(excluded, element, context);
            case CssPseudoClass.Has:
                return selector.Selectors is { } relatives && HasRelative(relatives, element, context);
            case CssPseudoClass.Root:
                return element.Parent is Document;
            case CssPseudoClass.Scope:
                return IsScope(element, context);
            case CssPseudoClass.Host:
                return IsHost(element, context) && (selector.Selectors is null || MatchesFromOutside(selector.Selectors, element));
            case CssPseudoClass.HostContext:
                return IsHost(element, context) && selector.Selectors is { } surroundings && HasHostContext(surroundings, element);
            case CssPseudoClass.Empty:
                return IsEmpty(element);
            case CssPseudoClass.FirstChild:
                RecordDependency(element, SiblingDependencies.Ends);
                return element.PreviousElementSibling is null;
            case CssPseudoClass.LastChild:
                RecordDependency(element, SiblingDependencies.Ends);
                return element.NextElementSibling is null;
            case CssPseudoClass.OnlyChild:
                RecordDependency(element, SiblingDependencies.Ends);
                return element.PreviousElementSibling is null && element.NextElementSibling is null;
            case CssPseudoClass.FirstOfType:
                RecordDependency(element, SiblingDependencies.Positions);
                return IsFirstOfType(element, false);
            case CssPseudoClass.LastOfType:
                RecordDependency(element, SiblingDependencies.Positions);
                return IsFirstOfType(element, true);
            case CssPseudoClass.OnlyOfType:
                RecordDependency(element, SiblingDependencies.Positions);
                return IsFirstOfType(element, false) && IsFirstOfType(element, true);
            case CssPseudoClass.NthChild:
                return MatchesPosition(selector, element, context, false);
            case CssPseudoClass.NthLastChild:
                return MatchesPosition(selector, element, context, true);
            case CssPseudoClass.NthOfType:
                RecordDependency(element, SiblingDependencies.Positions);
                return selector.Formula is { } formula && formula.Matches(GetPositions(element)?.GetTypePosition(element, false) ?? 1);
            case CssPseudoClass.NthLastOfType:
                RecordDependency(element, SiblingDependencies.Positions);
                return selector.Formula is { } lastFormula && lastFormula.Matches(GetPositions(element)?.GetTypePosition(element, true) ?? 1);
            case CssPseudoClass.Lang:
                return MatchesLanguage(selector.Arguments, element);
            case CssPseudoClass.Dir:
                return MatchesDirection(selector.Arguments, element);
            case CssPseudoClass.AnyLink:
            case CssPseudoClass.Link:
                return IsLink(element);
            case CssPseudoClass.Visited:
                // The control does not remember which links the user opened.
                return false;
            case CssPseudoClass.Hover:
                return _states.IsHovered(element);
            case CssPseudoClass.Active:
                return IsActive(element);
            case CssPseudoClass.Focus:
                return _document.HasFocus && _document.FocusTarget == element;
            case CssPseudoClass.FocusVisible:
                return _document.HasFocus && _document.FocusTarget == element && IsFocusVisible(element);
            case CssPseudoClass.FocusWithin:
                return _document.HasFocus && ElementStates.Includes(element, _states.PartFocus?.Owner ?? _document.FocusTarget);
            case CssPseudoClass.HasDataList:
                return element is InputElement { DataList: not null };
            case CssPseudoClass.CurrentOption:
                return _states.CurrentOption == element;
            case CssPseudoClass.Target:
                return _states.Targets.Contains(element);
            case CssPseudoClass.TargetCurrent:
                return HasState(element, PartState.Current);
            case CssPseudoClass.TargetBefore:
                return HasState(element, PartState.BeforeCurrent);
            case CssPseudoClass.TargetAfter:
                return HasState(element, PartState.AfterCurrent);
            case CssPseudoClass.Defined:
                return element is not HtmlElement || !element.CanBeCustom || element.IsCustom;
            case CssPseudoClass.State:
                return element.CustomElement is not null && HasCustomState(element, selector.Arguments[0]);
            default:
                return element is HtmlElement htmlElement && MatchesFieldState(selector.PseudoClass, htmlElement);
        }
    }

    // Whether a link in an element with "scroll-target-group" has a state of scroll marks.
    private bool HasState(Element element, PartState state)
    {
        return (_states.FindPart(new StyleTarget(element)) & state) != 0;
    }

    // The states of form fields, dialogs and similar elements.
    private static bool MatchesFieldState(CssPseudoClass pseudoClass, HtmlElement element)
    {
        switch (pseudoClass)
        {
            case CssPseudoClass.Checked:
                return element switch
                {
                    InputElement { FieldKind: FieldKind.CheckBox or FieldKind.RadioButton } input => input.IsChecked,
                    OptionElement option => option.IsSelected,
                    _ => false,
                };
            case CssPseudoClass.Indeterminate:
                return IsIndeterminate(element);
            case CssPseudoClass.Default:
                return IsDefault(element);
            case CssPseudoClass.Disabled:
                return CanBeDisabled(element) && element.IsActuallyDisabled;
            case CssPseudoClass.Enabled:
                return CanBeDisabled(element) && !element.IsActuallyDisabled;
            case CssPseudoClass.Required:
                return CanBeRequired(element) && element.HasAttribute(HtmlAttribute.Required);
            case CssPseudoClass.Optional:
                return element is InputElement or SelectElement or TextAreaElement or ButtonElement
                    && !(CanBeRequired(element) && element.HasAttribute(HtmlAttribute.Required));
            case CssPseudoClass.ReadWrite:
                return IsEditable(element);
            case CssPseudoClass.ReadOnly:
                return !IsEditable(element);
            case CssPseudoClass.PlaceholderShown:
                return element is TextFieldElement { Value: "" } field && field.HasAttribute(HtmlAttribute.Placeholder);
            case CssPseudoClass.Valid:
                return FindValidity(element) is true;
            case CssPseudoClass.Invalid:
                return FindValidity(element) is false;
            case CssPseudoClass.UserValid:
                return element is FormFieldElement { WasChangedByUser: true } && FindValidity(element) is true;
            case CssPseudoClass.UserInvalid:
                return element is FormFieldElement { WasChangedByUser: true } && FindValidity(element) is false;
            case CssPseudoClass.InRange:
                return IsInRange(element) is true;
            case CssPseudoClass.OutOfRange:
                return IsInRange(element) is false;
            case CssPseudoClass.Open:
                return element is DetailsElement { IsOpen: true } or DialogElement { IsOpen: true };
            case CssPseudoClass.PopoverOpen:
                return element.IsPopoverOpen;
            case CssPseudoClass.Modal:
                return element is DialogElement { IsModal: true };
            default:
                // The other states do not occur, for example those of players and full screens.
                return false;
        }
    }

    private static bool IsHost(Element element, SelectorContext context)
    {
        return element.ShadowRoot is { } root && root == context.Tree;
    }

    // The argument of ":host()" sees the host as a part of the tree outside.
    private bool MatchesFromOutside(CssSelectorList selectors, Element host)
    {
        var context = new SelectorContext(host.GetRoot() as ContainerNode ?? _document);
        return Matches(selectors, host, context);
    }

    private bool HasHostContext(CssSelectorList selectors, Element host)
    {
        for (Node? node = host; node is not null; node = node.ParentOrHost)
        {
            if (node is Element element && MatchesFromOutside(selectors, element))
            {
                return true;
            }
        }

        return false;
    }

    // Comments do not count, but white space does.
    private static bool IsEmpty(Element element)
    {
        foreach (var child in element.Children)
        {
            if (child is Element or Text { Data.Length: > 0 })
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsFirstOfType(Element element, bool isFromEnd)
    {
        var sibling = MoveOutward(element);
        while (sibling is not null && !sibling.Name.Equals(element.Name))
        {
            sibling = MoveOutward(sibling);
        }

        return sibling is null;

        Element? MoveOutward(Element current)
        {
            return isFromEnd
                ? current.NextElementSibling
                : current.PreviousElementSibling;
        }
    }

    private bool MatchesPosition(CssPseudoClassSelector selector, Element element, SelectorContext context, bool isFromEnd)
    {
        if (selector.Formula is not { } formula)
        {
            return false;
        }

        if (selector.Selectors is null)
        {
            RecordDependency(element, SiblingDependencies.Positions);
            return formula.Matches(GetPositions(element)?.GetPosition(element, isFromEnd) ?? 1);
        }

        // Only the siblings that match the other selector count.
        if (!Matches(selector.Selectors, element, context))
        {
            return false;
        }

        RecordDependency(element, SiblingDependencies.Siblings);
        var position = 1;
        var sibling = element;
        while (true)
        {
            sibling = isFromEnd
                ? sibling.NextElementSibling
                : sibling.PreviousElementSibling;
            if (sibling is null)
            {
                return formula.Matches(position);
            }

            if (Matches(selector.Selectors, sibling, context))
            {
                position++;
            }
        }
    }

    // The result is null for an element that does not have a parent.
    private SiblingPositions? GetPositions(Element element)
    {
        if (_changeCount != _document.ChangeCount)
        {
            _changeCount = _document.ChangeCount;
            _positions.Clear();
        }

        if (element.Parent is not { } parent)
        {
            return null;
        }

        if (!_positions.TryGetValue(parent, out var positions))
        {
            positions = new SiblingPositions(parent);
            _positions.Add(parent, positions);
        }

        return positions;
    }

    // Searches for an element that matches a selector such as "> img", which relates to this
    // element.
    private bool HasRelative(CssSelectorList selectors, Element element, SelectorContext context)
    {
        // The parser does not allow ":has()" inside another one, but "&" can still stand for
        // one.
        if (_isInRelative)
        {
            return false;
        }

        _isInRelative = true;
        var isFound = FindsRelative(selectors, element, context);
        _isInRelative = false;
        return isFound;
    }

    private bool FindsRelative(CssSelectorList selectors, Element element, SelectorContext context)
    {
        // For the style sheets in a shadow tree, the content of the host is this tree.
        var isHost = IsHost(element, context);
        var root = isHost
            ? element.ShadowRoot!
            : (ContainerNode)element;
        foreach (var selector in selectors.Selectors)
        {
            var combinator = selector.Compounds[^1].Combinator;
            var isBesideAnchor = combinator is CssCombinator.NextSibling or CssCombinator.SubsequentSibling;
            var isFound = isBesideAnchor
                ? !isHost && HasRelativeSibling(selector, element, context)
                : HasRelativeDescendant(selector, root, element, context);
            if (isFound)
            {
                return true;
            }
        }

        return false;
    }

    private bool HasRelativeSibling(CssSelector selector, Element anchor, SelectorContext context)
    {
        for (var sibling = anchor.NextElementSibling; sibling is not null; sibling = sibling.NextElementSibling)
        {
            if (!CountVisit())
            {
                return false;
            }

            if (Matches(selector, sibling, context, false, anchor) || (selector.Compounds.Length > 1 && HasRelativeDescendant(selector, sibling, anchor, context)))
            {
                return true;
            }

            if (selector.Compounds[^1].Combinator is CssCombinator.NextSibling && selector.Compounds.Length == 1)
            {
                break;
            }
        }

        return false;
    }

    private bool HasRelativeDescendant(CssSelector selector, ContainerNode root, Element anchor, SelectorContext context)
    {
        foreach (var node in root.Descendants)
        {
            if (node is not Element descendant)
            {
                continue;
            }

            if (!CountVisit())
            {
                return false;
            }

            if (Matches(selector, descendant, context, false, anchor))
            {
                return true;
            }
        }

        return false;
    }

    // The result is false after too many visits. A page could use ":has()" to keep the computer
    // busy.
    private bool CountVisit()
    {
        if (_visitCount >= _maximumVisitCount)
        {
            return false;
        }

        _visitCount++;
        return true;
    }

    private bool MatchesLanguage(ImmutableArray<string> ranges, Element element)
    {
        if (FindLanguage(element) is not { } language)
        {
            return false;
        }

        foreach (var range in ranges)
        {
            if (LanguageRange.Matches(range, language))
            {
                return true;
            }
        }

        return false;
    }

    // The language of the closest ancestor that has one, or else that of the document. The result
    // is null if nothing defines a language.
    private string? FindLanguage(Element element)
    {
        for (Node? node = element; node is not null; node = node.ParentOrHost)
        {
            if (node is Element current && FindOwnLanguage(current) is { } language)
            {
                return language;
            }
        }

        if (_languageChangeCount != _document.ChangeCount)
        {
            _languageChangeCount = _document.ChangeCount;
            _documentLanguage = DocumentLanguage.Find(_document);
        }

        return _documentLanguage;
    }

    // The attribute of XML is more important than that of HTML, which only counts for HTML and SVG
    // elements.
    private static string? FindOwnLanguage(Element element)
    {
        string? language = null;
        foreach (var attribute in element.Attributes.Entries)
        {
            if (attribute.Name is { LocalName: "lang", NamespaceUri: NamespaceUris.Xml })
            {
                return attribute.Value;
            }

            if (attribute.Name.Attribute is HtmlAttribute.Lang && element is HtmlElement or SvgElement)
            {
                language = attribute.Value;
            }
        }

        return language;
    }

    private static bool MatchesDirection(ImmutableArray<string> arguments, Element element)
    {
        return arguments[0].ToLowerInvariant() switch
        {
            "ltr" => !DirectionRules.IsRightToLeft(element),
            "rtl" => DirectionRules.IsRightToLeft(element),
            _ => false,
        };
    }

    // Text fields always show the focus. For other elements, this depends on how they got it.
    private bool IsFocusVisible(Element element)
    {
        return _document.IsFocusVisible ?? element is TextFieldElement or HtmlElement { IsContentEditable: true };
    }

    private static bool HasCustomState(Element element, string state)
    {
        return element.CustomStates?.Contains(state) ?? false;
    }

    private static bool CanBeDisabled(HtmlElement element)
    {
        return element is ButtonElement or InputElement or SelectElement or TextAreaElement or FieldSetElement or OptionGroupElement or OptionElement
            || element.IsCustomField;
    }

    private static bool CanBeRequired(HtmlElement element)
    {
        return element is SelectElement or TextAreaElement || (element is InputElement input && FieldRules.CanBeRequired(input.FieldKind));
    }

    private static bool IsEditable(HtmlElement element)
    {
        return element switch
        {
            InputElement input => FieldRules.CanBeReadOnly(input.FieldKind) && !input.IsReadOnly && !input.IsActuallyDisabled,
            TextAreaElement area => !area.IsReadOnly && !area.IsActuallyDisabled,
            _ => element.IsContentEditable,
        };
    }

    private static bool IsIndeterminate(HtmlElement element)
    {
        return element switch
        {
            InputElement { FieldKind: FieldKind.CheckBox } checkBox => checkBox.IsIndeterminate,
            InputElement { FieldKind: FieldKind.RadioButton } button => RadioGroups.FindChecked(button) is null,
            ProgressElement progress => !progress.HasAttribute(HtmlAttribute.Value),
            _ => false,
        };
    }

    private static bool IsDefault(HtmlElement element)
    {
        return element switch
        {
            InputElement { FieldKind: FieldKind.CheckBox or FieldKind.RadioButton } input => input.HasAttribute(HtmlAttribute.Checked),
            OptionElement option => option.HasAttribute(HtmlAttribute.Selected),
            ButtonElement or InputElement { FieldKind: FieldKind.Submit or FieldKind.Image } => ((FormFieldElement)element).Form?.DefaultButton == element,
            _ => false,
        };
    }

    // A form is valid if all of its fields are. The result is null for an element that is never
    // checked.
    private static bool? FindValidity(HtmlElement element)
    {
        switch (element)
        {
            case FormFieldElement { WillValidate: true } field:
                return field.Validity is ValidityProblems.None;
            case FormElement form:
                foreach (var item in form.Elements)
                {
                    if (item is FormFieldElement { WillValidate: true, Validity: not ValidityProblems.None })
                    {
                        return false;
                    }
                }

                return true;
            case FieldSetElement group:
                foreach (var item in group.Elements)
                {
                    if (item is FormFieldElement { WillValidate: true, Validity: not ValidityProblems.None })
                    {
                        return false;
                    }
                }

                return true;
            default:
                return null;
        }
    }

    // The result is null for a field that does not have a range.
    private static bool? IsInRange(HtmlElement element)
    {
        const ValidityProblems RangeProblems = ValidityProblems.RangeUnderflow | ValidityProblems.RangeOverflow;
        var hasRange = element is InputElement { WillValidate: true } input
            && FieldRules.IsNumeric(input.FieldKind)
            && (input.HasAttribute(HtmlAttribute.Min) || input.HasAttribute(HtmlAttribute.Max));
        return hasRange
            ? (((FormFieldElement)element).Validity & RangeProblems) == 0
            : null;
    }
}
