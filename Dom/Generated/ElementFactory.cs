// CodeGenerator produced this file from ElementClasses.txt. Change that file and run the tool
// again.

using System;
using HyperText.Dom.Elements;
using HyperText.Dom.MathMl;
using HyperText.Dom.Svg;

namespace HyperText.Dom;

// Chooses the class of an element.
internal static class ElementFactory
{
    public static HtmlElement Create(Document document, ElementName name, AttributeSet attributes)
    {
        switch (name.Tag)
        {
            case HtmlTag.Abbr:
            case HtmlTag.Acronym:
            case HtmlTag.Address:
            case HtmlTag.Article:
            case HtmlTag.Aside:
            case HtmlTag.B:
            case HtmlTag.Basefont:
            case HtmlTag.Bdi:
            case HtmlTag.Bdo:
            case HtmlTag.Big:
            case HtmlTag.Center:
            case HtmlTag.Cite:
            case HtmlTag.Code:
            case HtmlTag.Dd:
            case HtmlTag.Dfn:
            case HtmlTag.Dt:
            case HtmlTag.Em:
            case HtmlTag.Figcaption:
            case HtmlTag.Figure:
            case HtmlTag.Footer:
            case HtmlTag.Header:
            case HtmlTag.Hgroup:
            case HtmlTag.I:
            case HtmlTag.Kbd:
            case HtmlTag.Main:
            case HtmlTag.Mark:
            case HtmlTag.Nav:
            case HtmlTag.Nobr:
            case HtmlTag.Noembed:
            case HtmlTag.Noframes:
            case HtmlTag.Noscript:
            case HtmlTag.Plaintext:
            case HtmlTag.Rb:
            case HtmlTag.Rp:
            case HtmlTag.Rt:
            case HtmlTag.Rtc:
            case HtmlTag.Ruby:
            case HtmlTag.S:
            case HtmlTag.Samp:
            case HtmlTag.Search:
            case HtmlTag.Section:
            case HtmlTag.Small:
            case HtmlTag.Strike:
            case HtmlTag.Strong:
            case HtmlTag.Sub:
            case HtmlTag.Summary:
            case HtmlTag.Sup:
            case HtmlTag.Tt:
            case HtmlTag.U:
            case HtmlTag.Var:
            case HtmlTag.Wbr:
                return new HtmlElement(document, name, attributes);
            case HtmlTag.Applet:
            case HtmlTag.Bgsound:
            case HtmlTag.Camera:
            case HtmlTag.Command:
            case HtmlTag.Credential:
            case HtmlTag.Fencedframe:
            case HtmlTag.Geolocation:
            case HtmlTag.Image:
            case HtmlTag.Install:
            case HtmlTag.Keygen:
            case HtmlTag.Layer:
            case HtmlTag.Login:
            case HtmlTag.Menubar:
            case HtmlTag.Menuitem:
            case HtmlTag.Menuitemcheckbox:
            case HtmlTag.Menuitemradio:
            case HtmlTag.Menulist:
            case HtmlTag.Microphone:
            case HtmlTag.Nolayer:
            case HtmlTag.Persistentwidget:
            case HtmlTag.Submenu:
            case HtmlTag.Usermedia:
                return new UnknownElement(document, name, attributes);
            case HtmlTag.Html:
                return new RootElement(document, name, attributes);
            case HtmlTag.Head:
                return new HeadElement(document, name, attributes);
            case HtmlTag.Title:
                return new TitleElement(document, name, attributes);
            case HtmlTag.Base:
                return new BaseElement(document, name, attributes);
            case HtmlTag.Link:
                return new LinkElement(document, name, attributes);
            case HtmlTag.Meta:
                return new MetaElement(document, name, attributes);
            case HtmlTag.Style:
                return new StyleElement(document, name, attributes);
            case HtmlTag.Body:
                return new BodyElement(document, name, attributes);
            case HtmlTag.H1:
            case HtmlTag.H2:
            case HtmlTag.H3:
            case HtmlTag.H4:
            case HtmlTag.H5:
            case HtmlTag.H6:
                return new HeadingElement(document, name, attributes);
            case HtmlTag.P:
                return new ParagraphElement(document, name, attributes);
            case HtmlTag.Hr:
                return new HorizontalRuleElement(document, name, attributes);
            case HtmlTag.Pre:
            case HtmlTag.Listing:
            case HtmlTag.Xmp:
                return new PreformattedElement(document, name, attributes);
            case HtmlTag.Blockquote:
            case HtmlTag.Q:
                return new QuoteElement(document, name, attributes);
            case HtmlTag.Ol:
                return new OrderedListElement(document, name, attributes);
            case HtmlTag.Ul:
                return new UnorderedListElement(document, name, attributes);
            case HtmlTag.Menu:
                return new MenuElement(document, name, attributes);
            case HtmlTag.Li:
                return new ListItemElement(document, name, attributes);
            case HtmlTag.Dl:
                return new DescriptionListElement(document, name, attributes);
            case HtmlTag.Div:
                return new DivElement(document, name, attributes);
            case HtmlTag.A:
                return new AnchorElement(document, name, attributes);
            case HtmlTag.Data:
                return new DataElement(document, name, attributes);
            case HtmlTag.Time:
                return new TimeElement(document, name, attributes);
            case HtmlTag.Span:
                return new SpanElement(document, name, attributes);
            case HtmlTag.Br:
                return new LineBreakElement(document, name, attributes);
            case HtmlTag.Ins:
            case HtmlTag.Del:
                return new ModificationElement(document, name, attributes);
            case HtmlTag.Picture:
                return new PictureElement(document, name, attributes);
            case HtmlTag.Source:
                return new SourceElement(document, name, attributes);
            case HtmlTag.Img:
                return new ImageElement(document, name, attributes);
            case HtmlTag.Iframe:
                return new InlineFrameElement(document, name, attributes);
            case HtmlTag.Embed:
                return new EmbedElement(document, name, attributes);
            case HtmlTag.Object:
                return new ObjectElement(document, name, attributes);
            case HtmlTag.Video:
                return new VideoElement(document, name, attributes);
            case HtmlTag.Audio:
                return new AudioElement(document, name, attributes);
            case HtmlTag.Track:
                return new TrackElement(document, name, attributes);
            case HtmlTag.Map:
                return new MapElement(document, name, attributes);
            case HtmlTag.Area:
                return new AreaElement(document, name, attributes);
            case HtmlTag.Table:
                return new TableElement(document, name, attributes);
            case HtmlTag.Caption:
                return new TableCaptionElement(document, name, attributes);
            case HtmlTag.Col:
            case HtmlTag.Colgroup:
                return new TableColumnElement(document, name, attributes);
            case HtmlTag.Tbody:
            case HtmlTag.Thead:
            case HtmlTag.Tfoot:
                return new TableSectionElement(document, name, attributes);
            case HtmlTag.Tr:
                return new TableRowElement(document, name, attributes);
            case HtmlTag.Td:
            case HtmlTag.Th:
                return new TableCellElement(document, name, attributes);
            case HtmlTag.Form:
                return new FormElement(document, name, attributes);
            case HtmlTag.Label:
                return new LabelElement(document, name, attributes);
            case HtmlTag.Input:
                return new InputElement(document, name, attributes);
            case HtmlTag.Button:
                return new ButtonElement(document, name, attributes);
            case HtmlTag.Select:
                return new SelectElement(document, name, attributes);
            case HtmlTag.Datalist:
                return new DataListElement(document, name, attributes);
            case HtmlTag.Optgroup:
                return new OptionGroupElement(document, name, attributes);
            case HtmlTag.Option:
                return new OptionElement(document, name, attributes);
            case HtmlTag.Textarea:
                return new TextAreaElement(document, name, attributes);
            case HtmlTag.Output:
                return new OutputElement(document, name, attributes);
            case HtmlTag.Progress:
                return new ProgressElement(document, name, attributes);
            case HtmlTag.Meter:
                return new MeterElement(document, name, attributes);
            case HtmlTag.Fieldset:
                return new FieldSetElement(document, name, attributes);
            case HtmlTag.Legend:
                return new LegendElement(document, name, attributes);
            case HtmlTag.Selectedcontent:
                return new SelectedContentElement(document, name, attributes);
            case HtmlTag.Details:
                return new DetailsElement(document, name, attributes);
            case HtmlTag.Dialog:
                return new DialogElement(document, name, attributes);
            case HtmlTag.Script:
                return new ScriptElement(document, name, attributes);
            case HtmlTag.Template:
                return new TemplateElement(document, name, attributes);
            case HtmlTag.Slot:
                return new SlotElement(document, name, attributes);
            case HtmlTag.Canvas:
                return new CanvasElement(document, name, attributes);
            case HtmlTag.Marquee:
                return new MarqueeElement(document, name, attributes);
            case HtmlTag.Frameset:
                return new FrameSetElement(document, name, attributes);
            case HtmlTag.Frame:
                return new FrameElement(document, name, attributes);
            case HtmlTag.Dir:
                return new DirectoryElement(document, name, attributes);
            case HtmlTag.Font:
                return new FontElement(document, name, attributes);
            case HtmlTag.Param:
                return new ParameterElement(document, name, attributes);
            default:
                throw new ArgumentOutOfRangeException(nameof(name), name, "The tag does not have a class.");
        }
    }

    public static SvgElement CreateSvg(Document document, ElementName name, AttributeSet attributes)
    {
        switch (name.LocalName)
        {
            case "svg":
                return new SvgRootElement(document, name, attributes);
            case "g":
                return new SvgGroupElement(document, name, attributes);
            case "defs":
                return new SvgDefinitionsElement(document, name, attributes);
            case "desc":
                return new SvgDescriptionElement(document, name, attributes);
            case "metadata":
                return new SvgMetadataElement(document, name, attributes);
            case "title":
                return new SvgTitleElement(document, name, attributes);
            case "symbol":
                return new SvgSymbolElement(document, name, attributes);
            case "use":
                return new SvgUseElement(document, name, attributes);
            case "switch":
                return new SvgSwitchElement(document, name, attributes);
            case "style":
                return new SvgStyleElement(document, name, attributes);
            case "script":
                return new SvgScriptElement(document, name, attributes);
            case "rect":
                return new SvgRectangleElement(document, name, attributes);
            case "circle":
                return new SvgCircleElement(document, name, attributes);
            case "ellipse":
                return new SvgEllipseElement(document, name, attributes);
            case "line":
                return new SvgLineElement(document, name, attributes);
            case "polyline":
                return new SvgPolylineElement(document, name, attributes);
            case "polygon":
                return new SvgPolygonElement(document, name, attributes);
            case "path":
                return new SvgPathElement(document, name, attributes);
            case "text":
                return new SvgTextElement(document, name, attributes);
            case "tspan":
                return new SvgTextSpanElement(document, name, attributes);
            case "textPath":
                return new SvgTextPathElement(document, name, attributes);
            case "image":
                return new SvgImageElement(document, name, attributes);
            case "foreignObject":
                return new SvgForeignObjectElement(document, name, attributes);
            case "marker":
                return new SvgMarkerElement(document, name, attributes);
            case "linearGradient":
                return new SvgLinearGradientElement(document, name, attributes);
            case "radialGradient":
                return new SvgRadialGradientElement(document, name, attributes);
            case "stop":
                return new SvgStopElement(document, name, attributes);
            case "pattern":
                return new SvgPatternElement(document, name, attributes);
            case "clipPath":
                return new SvgClipPathElement(document, name, attributes);
            case "mask":
                return new SvgMaskElement(document, name, attributes);
            case "a":
                return new SvgAnchorElement(document, name, attributes);
            case "view":
                return new SvgViewElement(document, name, attributes);
            case "animate":
                return new SvgAnimateElement(document, name, attributes);
            case "set":
                return new SvgSetElement(document, name, attributes);
            case "animateMotion":
                return new SvgAnimateMotionElement(document, name, attributes);
            case "animateTransform":
                return new SvgAnimateTransformElement(document, name, attributes);
            case "mpath":
                return new SvgMotionPathElement(document, name, attributes);
            case "filter":
                return new SvgFilterElement(document, name, attributes);
            case "feBlend":
                return new SvgFilterBlendElement(document, name, attributes);
            case "feColorMatrix":
                return new SvgFilterColorMatrixElement(document, name, attributes);
            case "feComponentTransfer":
                return new SvgFilterComponentTransferElement(document, name, attributes);
            case "feComposite":
                return new SvgFilterCompositeElement(document, name, attributes);
            case "feConvolveMatrix":
                return new SvgFilterConvolveMatrixElement(document, name, attributes);
            case "feDiffuseLighting":
                return new SvgFilterDiffuseLightingElement(document, name, attributes);
            case "feDistantLight":
                return new SvgFilterDistantLightElement(document, name, attributes);
            case "fePointLight":
                return new SvgFilterPointLightElement(document, name, attributes);
            case "feSpotLight":
                return new SvgFilterSpotLightElement(document, name, attributes);
            case "feDisplacementMap":
                return new SvgFilterDisplacementMapElement(document, name, attributes);
            case "feDropShadow":
                return new SvgFilterDropShadowElement(document, name, attributes);
            case "feFlood":
                return new SvgFilterFloodElement(document, name, attributes);
            case "feFuncR":
                return new SvgFilterRedFunctionElement(document, name, attributes);
            case "feFuncG":
                return new SvgFilterGreenFunctionElement(document, name, attributes);
            case "feFuncB":
                return new SvgFilterBlueFunctionElement(document, name, attributes);
            case "feFuncA":
                return new SvgFilterAlphaFunctionElement(document, name, attributes);
            case "feGaussianBlur":
                return new SvgFilterGaussianBlurElement(document, name, attributes);
            case "feImage":
                return new SvgFilterImageElement(document, name, attributes);
            case "feMerge":
                return new SvgFilterMergeElement(document, name, attributes);
            case "feMergeNode":
                return new SvgFilterMergeNodeElement(document, name, attributes);
            case "feMorphology":
                return new SvgFilterMorphologyElement(document, name, attributes);
            case "feOffset":
                return new SvgFilterOffsetElement(document, name, attributes);
            case "feSpecularLighting":
                return new SvgFilterSpecularLightingElement(document, name, attributes);
            case "feTile":
                return new SvgFilterTileElement(document, name, attributes);
            case "feTurbulence":
                return new SvgFilterTurbulenceElement(document, name, attributes);
            default:
                return new SvgElement(document, name, attributes);
        }
    }

    public static MathMlElement CreateMathMl(Document document, ElementName name, AttributeSet attributes)
    {
        switch (name.LocalName)
        {
            case "a":
                return new MathMlAnchorElement(document, name, attributes);
            default:
                return new MathMlElement(document, name, attributes);
        }
    }
}
