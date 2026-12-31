using System;
using System.Collections.Immutable;
using HyperText.Css.Selectors;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using HyperText.Layout.Blocks;
using HyperText.Layout.Forms;
using HyperText.Layout.Geometry;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Boxes;

// Creates the content of form fields. Browsers use hidden elements for this, and style sheets can
// change some of them.
internal sealed partial class LayoutTreeBuilder
{
    private const string GroupIndent = "    ";

    // Some fields ignore the type of box that the document defines.
    private LayoutBlock? CreateField(Element element, ComputedStyle style)
    {
        return element switch
        {
            TextAreaElement => new LayoutBlock(_tree, element, style),
            SelectElement { DisplaySize: 1 } => new LayoutBlock(_tree, element, style, LayoutBoxKind.Flex),
            SelectElement => new LayoutBlock(_tree, element, style),
            InputElement { FieldKind: var kind } when kind is FieldKind.File || IsTextField(kind) || IsDateField(kind) => new LayoutBlock(_tree, element, style),
            _ => null,
        };
    }

    private static bool IsTextField(FieldKind kind)
    {
        return kind is
            FieldKind.Text or
            FieldKind.Search or
            FieldKind.Telephone or
            FieldKind.Uri or
            FieldKind.MailAddress or
            FieldKind.Password or
            FieldKind.Number;
    }

    private static bool IsDateField(FieldKind kind)
    {
        return kind is FieldKind.Date or FieldKind.Month or FieldKind.Week or FieldKind.Time or FieldKind.LocalDateTime;
    }

    // Returns true if the field does not display the children of the element.
    private bool AddFieldContent(Element element, ElementStyle style, LayoutBlock box)
    {
        switch (element)
        {
            case ButtonElement:
                box.Traits = CreateButtonTraits(false);
                return false;
            case InputElement input:
                AddInputContent(input, style, box);
                return true;
            case TextAreaElement area:
                AddTextArea(area, style, box);
                return true;
            case SelectElement { DisplaySize: 1 } select:
                AddMenuText(select, box);
                return true;
            case SelectElement select:
                AddOptions(select, box);
                return true;
            case OptionElement option:
                box.Add(new LayoutText(_tree, null, box.Style, FindOptionText(option)));
                return true;
            case OptionGroupElement group:
                AddGroupLabel(group, style, box);
                return false;
            case MeterElement meter:
                AddMeter(meter, style, box);
                return true;
            case ProgressElement progress:
                AddProgress(progress, style, box);
                return true;
            default:
                return false;
        }
    }

    private void AddInputContent(InputElement input, ElementStyle style, LayoutBlock box)
    {
        var kind = input.FieldKind;
        switch (kind)
        {
            case FieldKind.CheckBox:
            case FieldKind.RadioButton:
                AddCheckMark(input, style, box);
                break;
            case FieldKind.Submit:
                AddButtonText(input.GetAttribute(HtmlAttribute.Value) ?? _tree.Texts.Submit, box);
                break;
            case FieldKind.Reset:
                AddButtonText(input.GetAttribute(HtmlAttribute.Value) ?? _tree.Texts.Reset, box);
                break;
            case FieldKind.Button:
                AddButtonText(input.GetAttribute(HtmlAttribute.Value) ?? "", box);
                break;
            case FieldKind.File:
                AddFileField(input, style, box);
                break;
            case FieldKind.Range:
                AddSlider(input, style, box);
                break;
            case FieldKind.Color:
                AddColorField(input, style, box);
                break;
            case FieldKind.Text:
            case FieldKind.Search:
            case FieldKind.Telephone:
            case FieldKind.Uri:
            case FieldKind.MailAddress:
            case FieldKind.Password:
            case FieldKind.Number:
                AddTextField(input, style, box);
                break;
            case FieldKind.Date:
            case FieldKind.Month:
            case FieldKind.Week:
            case FieldKind.Time:
            case FieldKind.LocalDateTime:
                AddDateField(input, style, box);
                break;
            case FieldKind.Hidden:
            case FieldKind.Image:
                // The first one is never visible, and the other one is an image.
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(input), kind, "The type of the field is not defined.");
        }
    }

    // The theme draws the mark. If the document switches the theme off, it usually draws another
    // one with "::before".
    private void AddCheckMark(InputElement input, ElementStyle style, LayoutBlock box)
    {
        if (style.Style.Rare.ControlAppearance is ControlAppearance.CheckBox or ControlAppearance.RadioButton)
        {
            var size = LayoutUnit.FromPixels(ThemeSizes.CheckMark * style.Style.EffectiveZoom);
            box.Traits = new FixedSizeTraits(size, size) { BaselineEdge = BaselineEdge.Border };
        }

        var context = new AttachContext(box);
        AddGeneratedContent(input, style, CssPseudoElement.Before, context);
        AddGeneratedContent(input, style, CssPseudoElement.After, context);
    }

    private static FieldTraits CreateButtonTraits(bool keepsLineIfEmpty)
    {
        return new FieldTraits
        {
            Alignment = ContentAlignment.SafeCenter,
            BaselineEdge = BaselineEdge.Content,
            KeepsBaseline = true,
            KeepsLineIfEmpty = keepsLineIfEmpty,
        };
    }

    private void AddButtonText(string text, LayoutBlock box)
    {
        box.Traits = CreateButtonTraits(true);
        if (text.Length > 0)
        {
            box.Add(new LayoutText(_tree, null, box.Style, text));
        }
    }

    private void AddTextField(InputElement input, ElementStyle style, LayoutBlock box)
    {
        const int UsualCharacterCount = 20;
        var characterCount = input.Size;
        var countsArrows = true;
        if (input.FieldKind is FieldKind.Number)
        {
            // The attribute "size" does not have any effect here.
            var numberSize = NumberFieldSize.Find(input);
            characterCount = numberSize ?? UsualCharacterCount;
            countsArrows = numberSize is null;
        }

        var traits = new TextFieldTraits(characterCount);
        box.Traits = traits;
        var hasSuggestions = input.DataList is not null;
        var needsContainer = input.FieldKind is FieldKind.Search or FieldKind.Number || hasSuggestions;
        if (needsContainer)
        {
            AddPart(input, style, PartNames.TextFieldContainer, box, container =>
            {
                var view = new LayoutBlock(_tree, input, _tree.Styles.CreateEditingView(box.Style), pseudoElement: CssPseudoElement.InnerElement) { Parent = container };
                traits.Editor = AddEditor(input, input.VisibleText, box.Style, view, false);
                container.Add(view);
                if (input.FieldKind is FieldKind.Search && style.FindInnerElement(PartNames.SearchCancelButton) is { } cancelStyle)
                {
                    // The button keeps its place while the field is empty.
                    var usedStyle = input.VisibleText.Length == 0
                        ? _tree.Styles.CreateInvisible(cancelStyle)
                        : cancelStyle;
                    AddPart(input, usedStyle, PartNames.SearchCancelButton, container);
                }

                if (hasSuggestions)
                {
                    AddPart(input, style, PartNames.PickerIndicator, container, indicator => AddTriangle(input, indicator));
                }

                if (input.FieldKind is FieldKind.Number)
                {
                    AddPart(input, style, PartNames.SpinButton, container);
                }
            });
            traits.ArrowStyle = countsArrows
                ? null
                : style.FindInnerElement(PartNames.SpinButton);
        }
        else
        {
            traits.Editor = AddEditor(input, input.VisibleText, box.Style, box, false);
        }

        if (input.VisibleText.Length == 0)
        {
            AddPlaceholder(input, input.Placeholder.ReplaceLineEndings(""), style, box);
        }
    }

    private void AddTextArea(TextAreaElement area, ElementStyle style, LayoutBlock box)
    {
        var traits = new TextAreaTraits(area.Columns, area.Rows);
        box.Traits = traits;
        traits.Editor = AddEditor(area, area.VisibleText, box.Style, box, true);
        if (area.VisibleText.Length == 0)
        {
            AddPlaceholder(area, area.Placeholder, style, box);
        }
    }

    private LayoutBlock AddEditor(Element element, string text, ComputedStyle fieldStyle, LayoutContainer container, bool hasSeveralLines)
    {
        var hasFocus = element.Document.FocusTarget == element;
        var isEditable = element is not (TextAreaElement { IsReadOnly: true } or HtmlElement { IsActuallyDisabled: true });
        var style = _tree.Styles.CreateInnerEditor(fieldStyle, _tree.Fonts.GetMetrics(fieldStyle), hasSeveralLines, hasFocus, isEditable);
        var editor = new LayoutBlock(_tree, element, style, pseudoElement: CssPseudoElement.InnerElement)
        {
            Parent = container,
            Traits = new FieldTraits
            {
                KeepsLineIfEmpty = true,
                KeepsBaseline = true,
            },
        };
        if (hasSeveralLines)
        {
            AddLines(text, editor);
            if (text.EndsWith(LineBreak, StringComparison.Ordinal))
            {
                // The last break of a text usually does not start another line, but the user goes
                // on typing there.
                editor.Add(new LayoutText(_tree, null, style, LineBreak, LayoutTextKind.LineBreak));
            }
        }
        else if (text.Length > 0)
        {
            editor.Add(new LayoutText(_tree, null, style, text));
        }

        container.Add(editor);
        return editor;
    }

    // The breaks between the lines count even if the style ignores them in a text.
    private void AddLines(string text, LayoutBlock editor)
    {
        var isFirst = true;
        foreach (var line in text.ReplaceLineEndings(LineBreak).Split(LineBreak))
        {
            if (!isFirst)
            {
                editor.Add(new LayoutText(_tree, null, editor.Style, LineBreak, LayoutTextKind.LineBreak));
            }

            if (line.Length > 0)
            {
                editor.Add(new LayoutText(_tree, null, editor.Style, line));
            }

            isFirst = false;
        }
    }

    private void AddPlaceholder(Element element, string text, ElementStyle style, LayoutBlock box)
    {
        if (text.Length == 0 || style.FindPseudoElement(CssPseudoElement.Placeholder) is not { } partStyle || partStyle.Box.Display.IsNone)
        {
            return;
        }

        if (element.Document.FocusTarget == element)
        {
            partStyle = _tree.Styles.CreateWithoutEllipsis(partStyle);
        }

        var placeholder = new LayoutBlock(_tree, element, partStyle, pseudoElement: CssPseudoElement.Placeholder) { Parent = box };
        AddLines(text, placeholder);
        box.Traits!.Placeholder = placeholder;
        box.Add(placeholder);
    }

    // A list only displays some of its elements, but not the text between them.
    private void AddOptions(SelectElement select, LayoutBlock box)
    {
        box.Traits = new ListBoxTraits(select.DisplaySize);
        var context = new AttachContext(box);
        foreach (var child in select.ComposedChildren)
        {
            if (child is HtmlElement { Tag: HtmlTag.Option or HtmlTag.Optgroup or HtmlTag.Hr or HtmlTag.Span or HtmlTag.Div } element)
            {
                AddElement(element, context);
            }
        }
    }

    private void AddMenuText(SelectElement select, LayoutBlock box)
    {
        var options = select.Options;
        var texts = ImmutableArray.CreateBuilder<string>(options.Count + 1);
        for (var i = 0; i < options.Count; i++)
        {
            if (options[i] is OptionElement item)
            {
                texts.Add(FindIndentedText(item));
            }
        }

        if (select.IsMultiple)
        {
            // The number of selected options can also appear, and the largest number needs the most
            // room.
            texts.Add(FieldTexts.Insert(_tree.Texts.SeveralOptions, options.Count));
        }

        box.Traits = new MenuListTraits(texts.DrainToImmutable());
        var selectedOptions = select.SelectedOptions;
        var option = selectedOptions.Count == 1 || (selectedOptions.Count > 0 && !select.IsMultiple)
            ? selectedOptions[0] as OptionElement
            : null;
        var text = option is not null
            ? FindIndentedText(option)
            : "";
        if (option is null && select.IsMultiple)
        {
            text = FieldTexts.Insert(_tree.Texts.SeveralOptions, selectedOptions.Count);
        }

        var optionStyle = (option?.RenderingData as ElementStyle)?.Style;
        var textStyle = _tree.Styles.CreateMenuText(box.Style, _tree.Fonts.GetMetrics(box.Style), optionStyle);
        var content = new LayoutBlock(_tree, select, textStyle, pseudoElement: CssPseudoElement.InnerElement)
        {
            Parent = box,
            Traits = new FieldTraits { KeepsLineIfEmpty = true },
        };
        text = text.Trim();
        if (text.Length > 0)
        {
            content.Add(new LayoutText(_tree, null, textStyle, text));
        }

        box.Add(content);
    }

    private static string FindOptionText(OptionElement option)
    {
        return option.GetAttribute(HtmlAttribute.Label) is { Length: > 0 } label
            ? label
            : option.Text;
    }

    private static string FindIndentedText(OptionElement option)
    {
        return option.FindGroup() is null
            ? FindOptionText(option)
            : GroupIndent + FindOptionText(option);
    }

    private void AddGroupLabel(OptionGroupElement group, ElementStyle style, LayoutBlock box)
    {
        // A "legend" element replaces the label.
        foreach (var child in group.Children)
        {
            if (child is HtmlElement { Tag: HtmlTag.Legend })
            {
                return;
            }
        }

        AddPart(group, style, PartNames.GroupLabel, box, container =>
        {
            var text = AsciiWhiteSpace.Collapse(group.Label);
            if (text.Length > 0)
            {
                container.Add(new LayoutText(_tree, null, container.Style, text));
            }
        });
    }

    private void AddFileField(InputElement input, ElementStyle style, LayoutBlock box)
    {
        var texts = _tree.Texts;
        var traits = new FileFieldTraits(texts.NoFile);
        box.Traits = traits;
        if (style.FindPseudoElement(CssPseudoElement.FileSelectorButton) is { Box.Display.IsNone: false } buttonStyle)
        {
            var button = new LayoutBlock(_tree, input, buttonStyle, pseudoElement: CssPseudoElement.FileSelectorButton) { Parent = box, PartName = PartNames.FileButton };
            var buttonText = input.IsMultiple
                ? texts.ChooseFiles
                : texts.ChooseFile;
            AddButtonText(buttonText, button);
            traits.Button = button;
            box.Add(button);
        }

        var status = input.Files switch
        {
            [] => texts.NoFile,
            [var file] => file.Name,
            _ => FieldTexts.Insert(texts.SeveralFiles, input.Files.Length),
        };
        var span = new LayoutInline(_tree, null, _tree.CreateAnonymousStyle(box.Style, StyleDisplay.Inline)) { Parent = box };
        span.Add(new LayoutText(_tree, null, span.Style, status));
        box.Add(span);
    }

    private void AddSlider(InputElement input, ElementStyle style, LayoutBlock box)
    {
        box.Traits = new SliderTraits
        {
            Alignment = ContentAlignment.UnsafeCenter,
            BaselineEdge = BaselineEdge.Border,
        };
        AddPart(input, style, PartNames.SliderContainer, box, container =>
        {
            // A style sheet can turn the parts into something else, for example into inline
            // elements.
            if (container is LayoutBlock containerBlock)
            {
                containerBlock.Traits = new FieldTraits { HidesBaseline = true };
            }

            AddPart(input, style, PartNames.SliderTrack, container, track =>
            {
                AddPart(input, style, PartNames.SliderThumb, track, thumb =>
                {
                    if (thumb is LayoutBlock block)
                    {
                        block.Traits = new FieldTraits { ThumbPosition = input.SliderPosition };
                    }
                });
            });
        });
    }

    private void AddColorField(InputElement input, ElementStyle style, LayoutBlock box)
    {
        box.Traits = new FieldTraits { Alignment = ContentAlignment.UnsafeCenter };
        AddPart(input, style, PartNames.ColorContainer, box, container =>
        {
            if (style.FindInnerElement(PartNames.ColorSwatch) is not { } swatchStyle)
            {
                return;
            }

            if (FieldColors.Find(input.Value) is { } color)
            {
                swatchStyle = _tree.Styles.CreateFilled(swatchStyle, color);
            }

            AddPart(input, swatchStyle, PartNames.ColorSwatch, container);
        });
    }

    // The theme draws the whole bar. If the document switches the theme off, the parts have colors
    // of their own.
    private void AddProgress(ProgressElement progress, ElementStyle style, LayoutBlock box)
    {
        if (style.Style.Rare.ControlAppearance is ControlAppearance.ProgressBar)
        {
            return;
        }

        AddPart(progress, style, PartNames.ProgressContainer, box, container =>
        {
            AddPart(progress, style, PartNames.ProgressBar, container, bar =>
            {
                if (style.FindInnerElement(PartNames.ProgressValue) is { } valueStyle)
                {
                    AddPart(progress, _tree.Styles.CreateBarValue(valueStyle, progress.Position), PartNames.ProgressValue, bar);
                }
            });
        });
    }

    private void AddMeter(MeterElement meter, ElementStyle style, LayoutBlock box)
    {
        AddPart(meter, style, PartNames.MeterContainer, box, container =>
        {
            AddPart(meter, style, PartNames.MeterBar, container, bar =>
            {
                var name = MeterRules.FindRegion(meter) switch
                {
                    MeterRegion.Good => PartNames.MeterGoodValue,
                    MeterRegion.Middle => PartNames.MeterMiddleValue,
                    MeterRegion.Bad => PartNames.MeterBadValue,
                    _ => throw new InvalidOperationException("The region is not defined."),
                };
                if (style.FindInnerElement(name) is { } valueStyle)
                {
                    AddPart(meter, _tree.Styles.CreateBarValue(valueStyle, MeterRules.FindFraction(meter)), name, bar);
                }
            });
        });
    }

    private void AddPart(Element element, ElementStyle style, string name, LayoutContainer parent, Action<LayoutContainer>? addContent = null)
    {
        if (style.FindInnerElement(name) is { } partStyle)
        {
            AddPart(element, partStyle, name, parent, addContent);
        }
    }

    private void AddPart(Element element, ComputedStyle style, string name, LayoutContainer parent, Action<LayoutContainer>? addContent = null)
    {
        if (style.Box.Display.IsNone || style.Box.Display.IsContents)
        {
            return;
        }

        // The style engine does not know that the part is in a flexbox.
        if (parent is LayoutBox { Kind: LayoutBoxKind.Flex } && style.Box.Display.IsInline)
        {
            style = _tree.Styles.CreateWithDisplay(style, style.Box.Display.ToBlock());
        }

        var node = CreateNode(element, style, CssPseudoElement.InnerElement);
        node.Parent = parent;
        if (node is LayoutContainer container)
        {
            container.PartName = name;
            addContent?.Invoke(container);
        }

        parent.Add(node);
    }
}
