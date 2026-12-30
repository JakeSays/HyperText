using System;
using System.Globalization;
using System.Linq;
using System.Reflection;
using HyperText.Dom.Elements;
using HyperText.Dom.Events;
using HyperText.Dom.Geometry;
using HyperText.Dom.MathMl;
using HyperText.Dom.Svg;
using Xunit;

namespace HyperText.Dom.Tests;

// The classes for the elements of SVG. The initial values come from the Web Platform Tests, svg/types/scripted.
public sealed class SvgElementTests
{
    private const string SvgAddress = "http://www.w3.org/2000/svg";

    private readonly Page _page = new("");

    [Theory]
    [InlineData("svg", typeof(SvgRootElement))]
    [InlineData("rect", typeof(SvgRectangleElement))]
    [InlineData("s:rect", typeof(SvgRectangleElement))]
    [InlineData("linearGradient", typeof(SvgLinearGradientElement))]
    [InlineData("lineargradient", typeof(SvgElement))]
    [InlineData("feFuncR", typeof(SvgFilterRedFunctionElement))]
    [InlineData("glyphRef", typeof(SvgElement))]
    [InlineData("other", typeof(SvgElement))]
    public void EachTagHasAClass(string tag, Type expected)
    {
        var element = _page.Document.CreateElementWithNamespace(SvgAddress, tag);
        Assert.Equal(expected, element.GetType());
        Assert.Equal(expected, element.Clone(true).GetType());
    }

    [Fact]
    public void TheParserCreatesTheSameClasses()
    {
        var page = new Page("<svg id=a><lineargradient id=b></lineargradient><foreignobject><p id=c></p></foreignobject></svg><math id=d><a id=e></a></math>");
        page.FindElement<SvgRootElement>("a");
        page.FindElement<SvgLinearGradientElement>("b");
        page.FindElement<ParagraphElement>("c");
        Assert.Equal(typeof(MathMlElement), page.FindElement("d").GetType());
        page.FindElement<MathMlAnchorElement>("e");
    }

    // Each entry contains the property, the attribute and the initial value.
    [Theory]
    [InlineData("circle", "CenterX cx 0, CenterY cy 0, Radius r 0, PathLength pathLength 0")]
    [InlineData("ellipse", "CenterX cx 0, CenterY cy 0, RadiusX rx 0, RadiusY ry 0")]
    [InlineData("filter", "X x -10%, Y y -10%, Width width 120%, Height height 120%")]
    [InlineData("feFlood", "X x 0%, Y y 0%, Width width 100%, Height height 100%")]
    [InlineData("foreignObject", "X x 0, Y y 0, Width width 0, Height height 0")]
    [InlineData("image", "X x 0, Y y 0, Width width 0, Height height 0")]
    [InlineData("line", "X1 x1 0, Y1 y1 0, X2 x2 0, Y2 y2 0")]
    [InlineData("linearGradient", "X1 x1 0%, Y1 y1 0%, X2 x2 100%, Y2 y2 0%")]
    [InlineData("marker", "ReferenceX refX 0, ReferenceY refY 0, MarkerWidth markerWidth 3, MarkerHeight markerHeight 3")]
    [InlineData("mask", "X x -10%, Y y -10%, Width width 120%, Height height 120%")]
    [InlineData("pattern", "X x 0, Y y 0, Width width 0, Height height 0")]
    [InlineData("radialGradient", "CenterX cx 50%, CenterY cy 50%, Radius r 50%, FocusX fx 50%, FocusY fy 50%, FocusRadius fr 0%")]
    [InlineData("rect", "X x 0, Y y 0, Width width 0, Height height 0, RadiusX rx 0, RadiusY ry 0")]
    [InlineData("svg", "X x 0, Y y 0, Width width 100%, Height height 100%")]
    [InlineData("text", "TextLength textLength 0")]
    [InlineData("textPath", "StartOffset startOffset 0")]
    [InlineData("use", "X x 0, Y y 0, Width width 0, Height height 0")]
    [InlineData("feFuncA", "Slope slope 1, Intercept intercept 0, Amplitude amplitude 1, Exponent exponent 1, Offset offset 0")]
    [InlineData("feComposite", "K1 k1 0, K2 k2 0, K3 k3 0, K4 k4 0")]
    [InlineData("feConvolveMatrix", "Divisor divisor 1, Bias bias 0, TargetX targetX 0, TargetY targetY 0, OrderX order 3, OrderY order 3")]
    [InlineData("feConvolveMatrix", "KernelUnitLengthX kernelUnitLength 0, KernelUnitLengthY kernelUnitLength 0")]
    [InlineData("feDiffuseLighting", "SurfaceScale surfaceScale 1, DiffuseConstant diffuseConstant 1, KernelUnitLengthX kernelUnitLength 0")]
    [InlineData("feDisplacementMap", "Scale scale 0")]
    [InlineData("feDistantLight", "Azimuth azimuth 0, Elevation elevation 0")]
    [InlineData("feDropShadow", "OffsetX dx 2, OffsetY dy 2, StandardDeviationX stdDeviation 2, StandardDeviationY stdDeviation 2")]
    [InlineData("feGaussianBlur", "StandardDeviationX stdDeviation 0, StandardDeviationY stdDeviation 0")]
    [InlineData("feMorphology", "RadiusX radius 0, RadiusY radius 0")]
    [InlineData("feOffset", "OffsetX dx 0, OffsetY dy 0")]
    [InlineData("fePointLight", "X x 0, Y y 0, Z z 0")]
    [InlineData("feSpecularLighting", "SurfaceScale surfaceScale 1, SpecularConstant specularConstant 1, SpecularExponent specularExponent 1")]
    [InlineData("feSpotLight", "X x 0, Y y 0, Z z 0, PointsAtX pointsAtX 0, PointsAtY pointsAtY 0, PointsAtZ pointsAtZ 0")]
    [InlineData("feSpotLight", "SpecularExponent specularExponent 1, LimitingConeAngle limitingConeAngle 0")]
    [InlineData("feTurbulence", "BaseFrequencyX baseFrequency 0, BaseFrequencyY baseFrequency 0, Seed seed 0, OctaveCount numOctaves 1")]
    [InlineData("stop", "Offset offset 0")]
    public void AWrongValueMeansTheInitialOne(string tag, string entries)
    {
        foreach (var entry in entries.Split(", "))
        {
            var parts = entry.Split(' ');
            var element = Create<SvgElement>(tag);
            var property = GetProperty(element, parts[0]);
            Assert.Equal(parts[2], Format(property.GetValue(element)));
            element.SetAttribute(parts[1], " 42 ");
            Assert.Equal("42", Format(property.GetValue(element)));
            foreach (var text in new[] { "foobar", "", "5xx", "5.", "--3", "-" })
            {
                element.SetAttribute(parts[1], text);
                Assert.Equal(parts[2], Format(property.GetValue(element)));
                Assert.Equal(text, element.GetAttribute(parts[1]));
            }

            // The getter and the setter fit together.
            element.SetAttribute(parts[1], "7");
            var value = property.GetValue(element);
            element.SetAttribute(parts[1], "foobar");
            property.SetValue(element, value);
            Assert.Equal("7", Format(property.GetValue(element)));
        }
    }

    // Each entry contains the property, the attribute, the initial value, and a keyword with its value.
    [Theory]
    [InlineData("clipPath", "ClipPathUnits clipPathUnits UserSpaceOnUse objectBoundingBox ObjectBoundingBox")]
    [InlineData("filter", "FilterUnits filterUnits ObjectBoundingBox userSpaceOnUse UserSpaceOnUse")]
    [InlineData("filter", "PrimitiveUnits primitiveUnits UserSpaceOnUse objectBoundingBox ObjectBoundingBox")]
    [InlineData("linearGradient", "GradientUnits gradientUnits ObjectBoundingBox userSpaceOnUse UserSpaceOnUse")]
    [InlineData("radialGradient", "SpreadMethod spreadMethod Pad reflect Reflect")]
    [InlineData("mask", "MaskUnits maskUnits ObjectBoundingBox userSpaceOnUse UserSpaceOnUse")]
    [InlineData("mask", "MaskContentUnits maskContentUnits UserSpaceOnUse objectBoundingBox ObjectBoundingBox")]
    [InlineData("pattern", "PatternUnits patternUnits ObjectBoundingBox userSpaceOnUse UserSpaceOnUse")]
    [InlineData("pattern", "PatternContentUnits patternContentUnits UserSpaceOnUse objectBoundingBox ObjectBoundingBox")]
    [InlineData("marker", "MarkerUnits markerUnits StrokeWidth userSpaceOnUse UserSpaceOnUse")]
    [InlineData("text", "LengthAdjustment lengthAdjust Spacing spacingAndGlyphs SpacingAndGlyphs")]
    [InlineData("textPath", "Method method Align stretch Stretch")]
    [InlineData("textPath", "Spacing spacing Exact auto Auto")]
    [InlineData("textPath", "Side side Left right Right")]
    [InlineData("feBlend", "Mode mode Normal color-dodge ColorDodge")]
    [InlineData("feColorMatrix", "Type type Matrix hueRotate HueRotate")]
    [InlineData("feFuncB", "Type type Identity gamma Gamma")]
    [InlineData("feComposite", "Operator operator Over lighter Lighter")]
    [InlineData("feConvolveMatrix", "EdgeMode edgeMode Duplicate wrap Wrap")]
    [InlineData("feGaussianBlur", "EdgeMode edgeMode None duplicate Duplicate")]
    [InlineData("feDisplacementMap", "HorizontalChannel xChannelSelector Alpha R Red")]
    [InlineData("feDisplacementMap", "VerticalChannel yChannelSelector Alpha G Green")]
    [InlineData("feMorphology", "Operator operator Erode dilate Dilate")]
    [InlineData("feTurbulence", "Type type Turbulence fractalNoise FractalNoise")]
    [InlineData("feTurbulence", "Stitching stitchTiles NoStitch stitch Stitch")]
    public void AnUnknownKeywordMeansTheInitialOne(string tag, string entry)
    {
        var parts = entry.Split(' ');
        var element = Create<SvgElement>(tag);
        var property = GetProperty(element, parts[0]);
        Assert.Equal(parts[2], property.GetValue(element)!.ToString());
        element.SetAttribute(parts[1], parts[3]);
        var value = property.GetValue(element);
        Assert.Equal(parts[4], value!.ToString());
        foreach (var text in new[] { "foobar", "", $" {parts[3]}", $"{parts[3]}x" })
        {
            element.SetAttribute(parts[1], text);
            Assert.Equal(parts[2], property.GetValue(element)!.ToString());
        }

        property.SetValue(element, value);
        Assert.Equal(parts[3], element.GetAttribute(parts[1]));
    }

    [Fact]
    public void AnUndefinedKeywordCannotBeSet()
    {
        var element = Create<SvgFilterBlendElement>("feBlend");
        Assert.Throws<ArgumentOutOfRangeException>(() => element.Mode = (SvgBlendMode)100);
        Assert.Null(element.GetAttribute("mode"));
    }

    [Theory]
    [InlineData(" 3 ", 3, 3)]
    [InlineData(" 3 4 ", 3, 4)]
    [InlineData("3,4", 3, 4)]
    [InlineData("3, 4", 3, 4)]
    [InlineData("3 abc", 2, 2)]
    [InlineData("3px", 2, 2)]
    [InlineData("3 4 5", 2, 2)]
    public void OneAttributeCanContainTwoNumbers(string text, double expectedX, double expectedY)
    {
        var element = Create<SvgFilterDropShadowElement>("feDropShadow");
        element.SetAttribute("stdDeviation", text);
        Assert.Equal(expectedX, element.StandardDeviationX);
        Assert.Equal(expectedY, element.StandardDeviationY);
    }

    [Fact]
    public void OneOfTwoNumbersCanChange()
    {
        var element = Create<SvgFilterDropShadowElement>("feDropShadow");
        element.StandardDeviationX = 5;
        Assert.Equal("5 2", element.GetAttribute("stdDeviation"));
        element.StandardDeviationY = 1.5;
        Assert.Equal("5 1.5", element.GetAttribute("stdDeviation"));
        element.SetStandardDeviation(1, 3);
        Assert.Equal("1 3", element.GetAttribute("stdDeviation"));
        Assert.Throws<ArgumentOutOfRangeException>(() => element.StandardDeviationX = double.NaN);
        Assert.Throws<ArgumentOutOfRangeException>(() => element.OffsetX = double.PositiveInfinity);
    }

    [Theory]
    [InlineData("10,10 70,10 40,50 20", "10 10|70 10|40 50")]
    [InlineData("10-10.5.5", "10 -10.5")]
    [InlineData("1 2 3 4,", "1 2|3 4")]
    [InlineData("bogus 10,10 70,10", "")]
    [InlineData(",10,10 70,10", "")]
    [InlineData(",", "")]
    [InlineData("   ", "")]
    public void AShapeHasPoints(string text, string expected)
    {
        var element = Create<SvgPolygonElement>("polygon");
        element.SetAttribute("points", text);
        Assert.Equal(expected, string.Join('|', element.Points));
        Assert.Equal(text, element.GetAttribute("points"));
    }

    [Fact]
    public void ListsReplaceTheWholeAttribute()
    {
        var text = Create<SvgTextElement>("text");
        text.X = [1, new SvgLength(50, LengthUnit.Percentage)];
        text.Rotations = [10, 20.5];
        text.Transforms = [SvgTransform.CreateScaling(2), SvgTransform.CreateRotation(45)];
        text.SystemLanguages = ["en", "de"];
        text.RequiredExtensions = ["urn:a", "urn:b"];
        Assert.Equal("1 50%", text.GetAttribute("x"));
        Assert.Equal("10 20.5", text.GetAttribute("rotate"));
        Assert.Equal("scale(2 2) rotate(45)", text.GetAttribute("transform"));
        Assert.Equal("en, de", text.GetAttribute("systemLanguage"));
        Assert.Equal(["en", "de"], text.SystemLanguages);
        Assert.Equal(["urn:a", "urn:b"], text.RequiredExtensions);
        text.SetAttribute("rotate", "1 2 x");
        Assert.Empty(text.Rotations);

        var line = Create<SvgPolylineElement>("polyline");
        line.Points = [new(1, 2), new(3.5, 4)];
        Assert.Equal("1 2 3.5 4", line.GetAttribute("points"));
        line.Points = default;
        Assert.Equal("", line.GetAttribute("points"));
    }

    // From the test systemLanguage-parsing.
    [Theory]
    [InlineData(null, "")]
    [InlineData("", "[]")]
    [InlineData(" \t\nen, fr\t\n ", "[en][fr]")]
    [InlineData("en-US , zh-Hans", "[en-US][zh-Hans]")]
    [InlineData("en,,fr", "[en][][fr]")]
    [InlineData(",", "[][]")]
    public void LanguagesHaveCommasBetweenThem(string? text, string expected)
    {
        var element = Create<SvgGroupElement>("g");
        if (text is not null)
        {
            element.SetAttribute("systemLanguage", text);
        }

        var words = element.SystemLanguages.Select(word => $"[{word}]");
        Assert.Equal(expected, string.Concat(words));
    }

    [Theory]
    [InlineData("0 0 200 100", "0 0 200 100")]
    [InlineData(" -1,-2,3,4 ", "-1 -2 3 4")]
    [InlineData("0 0 0 0", "0 0 0 0")]
    [InlineData("0 0 -1 10", null)]
    [InlineData("0 0 10", null)]
    [InlineData("0 0 10 10 10", null)]
    [InlineData("0 0 10 10px", null)]
    [InlineData("0 0 10 10 , ", null)]
    [InlineData("none", null)]
    public void AViewBoxIsARectangle(string text, string? expected)
    {
        var element = Create<SvgRootElement>("svg");
        element.SetAttribute("viewBox", text);
        Assert.Equal(expected, element.ViewBox?.ToString());
    }

    [Fact]
    public void AnImageKnowsItsPlace()
    {
        var element = Create<SvgRootElement>("svg");
        Assert.Null(element.ViewBox);
        element.ViewBox = new DomRectangle(0, 1, 2, 3);
        Assert.Equal("0 1 2 3", element.GetAttribute("viewBox"));
        element.ViewBox = null;
        Assert.False(element.HasAttribute("viewBox"));
        Assert.Equal(SvgAlignment.Center, element.AspectRatio.Alignment);
        element.AspectRatio = new(SvgAlignment.TopLeft, SvgScaling.Cover);
        Assert.Equal("xMinYMin slice", element.GetAttribute("preserveAspectRatio"));
        element.SetAttribute("preserveAspectRatio", "xminymin");
        Assert.Equal(default, element.AspectRatio);
    }

    [Theory]
    [InlineData(null, SvgMarkerOrientation.Angle, "0")]
    [InlineData("auto", SvgMarkerOrientation.Auto, "0")]
    [InlineData("auto-start-reverse", SvgMarkerOrientation.AutoStartReverse, "0")]
    [InlineData("90deg", SvgMarkerOrientation.Angle, "90deg")]
    [InlineData("AUTO", SvgMarkerOrientation.Angle, "0")]
    public void AMarkerHasADirection(string? text, SvgMarkerOrientation expectedKind, string expectedAngle)
    {
        var element = Create<SvgMarkerElement>("marker");
        if (text is not null)
        {
            element.Orientation = text;
        }

        Assert.Equal(expectedKind, element.OrientationKind);
        Assert.Equal(expectedAngle, element.OrientationAngle.ToString());
    }

    [Fact]
    public void TheDirectionOfAMarkerCanChange()
    {
        var element = Create<SvgMarkerElement>("marker");
        element.OrientationKind = SvgMarkerOrientation.Auto;
        Assert.Equal("auto", element.Orientation);
        element.OrientationKind = SvgMarkerOrientation.Angle;
        Assert.Equal("0", element.Orientation);
        element.OrientationAngle = new SvgAngle(0.5, AngleUnit.Turn);
        Assert.Equal("0.5turn", element.Orientation);
        element.OrientationKind = SvgMarkerOrientation.Angle;
        Assert.Equal("0.5turn", element.Orientation);
        element.OrientationKind = SvgMarkerOrientation.AutoStartReverse;
        Assert.Equal("auto-start-reverse", element.Orientation);
    }

    [Theory]
    [InlineData("50%", 0.5)]
    [InlineData("0.25", 0.25)]
    [InlineData("150%", 1.5)]
    [InlineData("50px", 0)]
    public void AColorOfAGradientHasAPlace(string text, double expected)
    {
        var element = Create<SvgStopElement>("stop");
        element.SetAttribute("offset", text);
        Assert.Equal(expected, element.Offset);
    }

    [Fact]
    public void AnAttributeInANamespaceIsAnotherOne()
    {
        var element = Create<SvgRectangleElement>("rect");
        element.SetAttributeWithNamespace("urn:a", "x", "5");
        Assert.Equal(0, element.X.Number);
        element.X = 6;
        Assert.Equal("5", element.GetAttributeWithNamespace("urn:a", "x"));
        Assert.Equal("6", element.GetAttributeWithNamespace(null, "x"));
    }

    // From the test SVGElement.ownerSVGElement-01.
    [Theory]
    [InlineData("top", null)]
    [InlineData("rect", "top")]
    [InlineData("title", "top")]
    [InlineData("inner", "top")]
    [InlineData("polygon", "inner")]
    [InlineData("foreign", null)]
    [InlineData("foreign-inner", "foreign")]
    public void AnElementKnowsItsImage(string id, string? expected)
    {
        const string Markup = """
            <svg id=top><rect id=rect></rect><g><circle><title id=title></title></circle>
            <svg id=inner><polygon id=polygon></polygon></svg>
            <foreignObject><svg id=foreign><svg id=foreign-inner></svg></svg></foreignObject></g></svg>
            """;
        var page = new Page(Markup);
        var element = page.FindElement<SvgElement>(id);
        Assert.Equal(expected, element.OwnerSvg?.Id);

        // The result is the same outside of a document.
        page.FindElement("top").Remove();
        Assert.Equal(expected, element.OwnerSvg?.Id);
    }

    [Fact]
    public void AnElementKnowsItsViewport()
    {
        var page = new Page("<svg id=a><symbol id=b><rect id=c></rect></symbol><g id=d></g></svg>");
        Assert.Same(page.FindElement("b"), page.FindElement<SvgElement>("c").ViewportElement);
        Assert.Same(page.FindElement("a"), page.FindElement<SvgElement>("d").ViewportElement);
        Assert.Null(page.FindElement<SvgElement>("a").ViewportElement);
    }

    [Fact]
    public void AnImageFindsItsElements()
    {
        var page = new Page("<p id=b></p><svg id=a><g id=b></g></svg>");
        var image = page.FindElement<SvgRootElement>("a");
        Assert.IsType<SvgGroupElement>(image.FindElementById("b"));
        Assert.Null(image.FindElementById("a"));
        Assert.Null(image.FindElementById(""));
        Assert.Null(page.Document.RootSvg);
    }

    [Theory]
    [InlineData("<animate id=x></animate>", "g")]
    [InlineData("<animate id=x href='#r'></animate>", "r")]
    [InlineData("<animate id=x xlink:href='#r'></animate>", "r")]
    [InlineData("<animate id=x href='#r' xlink:href='#g'></animate>", "r")]
    [InlineData("<animate id=x href='#%C3%A4'></animate>", "ä")]
    [InlineData("<animate id=x href='page?old#r'></animate>", "r")]
    [InlineData("<animate id=x href='other#r'></animate>", null)]
    [InlineData("<animate id=x href='#missing'></animate>", null)]
    [InlineData("<animate id=x href='#p'></animate>", null)]
    [InlineData("<animate id=x href=''></animate>", null)]
    public void AnAnimationHasATarget(string markup, string? expected)
    {
        var page = new Page($"<p id=p></p><svg><rect id=r></rect><rect id=ä></rect><g id=g>{markup}</g></svg>");
        Assert.Equal(expected, page.FindElement<SvgAnimateElement>().TargetElement?.Id);
    }

    [Fact]
    public void ATimeEventHasANumber()
    {
        var options = new TimeEventOptions
        {
            Detail = 3,
        };
        Assert.Equal(3, new TimeEvent("repeatEvent", options).Detail);
        Assert.Equal(0, new TimeEvent("beginEvent").Detail);
    }

    private static PropertyInfo GetProperty(SvgElement element, string name)
    {
        return element.GetType().GetProperty(name)!;
    }

    private static string Format(object? value)
    {
        return Convert.ToString(value, CultureInfo.InvariantCulture)!;
    }

    private TElement Create<TElement>(string tag)
        where TElement : SvgElement
    {
        return Assert.IsType<TElement>(_page.Document.CreateElementWithNamespace(SvgAddress, tag), false);
    }
}
