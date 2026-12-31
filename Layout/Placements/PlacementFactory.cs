using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Drawing;
using System.Numerics;
using System.Runtime.CompilerServices;
using HyperText.Css;
using HyperText.Dom;
using HyperText.Layout.Backgrounds;
using HyperText.Layout.Borders;
using HyperText.Layout.Boxes;
using HyperText.Layout.Forms;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Images;
using HyperText.Layout.Inline;
using HyperText.Layout.Lists;
using HyperText.Layout.Planes;
using HyperText.Layout.Positions;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Layout.Tables;
using HyperText.Layout.Text;
using HyperText.Style;
using HyperText.Style.Values;
using TextNode = HyperText.Dom.Text;

namespace HyperText.Layout.Placements;

// Describes the boxes, lines and texts of a finished layout for an application.
internal sealed class PlacementFactory
{
    private readonly FontProvider _fonts;
    private readonly InlineAreaFinder _inlineAreas = new();
    private readonly Dictionary<BoxKey, BoxPlacement> _boxes = [];

    // The boxes of each element in the order of the page. The parts of an element, such as
    // "::before", do not count.
    public Dictionary<Element, List<BoxPlacement>> ElementBoxes { get; } = [];

    public PlacementFactory(FontProvider fonts)
    {
        _fonts = fonts;
    }

    // Describes a box with everything in it. The space is that around the box.
    public BoxPlacement Add(BoxFragment box, PhysicalOffset offset, PlacementSpace space)
    {
        return Add(box, offset, PlaneTransform.Container, new Plane(Matrix4x4.Identity, space.Matrix), space);
    }

    // The description of a box. If it does not exist yet, the space is that of the box. This is the
    // case for copies of elements in SVG images.
    public BoxPlacement Find(BoxFragment box, PhysicalOffset offset, PlacementSpace space)
    {
        return _boxes.TryGetValue(new BoxKey(box, offset), out var placement)
            ? placement
            : Add(box, offset, space);
    }

    // The description of an inline element or of a text in the lines of a block. The offset is that
    // of the block, and the index is the number of the item.
    public Placement? FindItem(BoxFragment block, PhysicalOffset offset, int index, PlacementSpace space)
    {
        return Find(block, offset, space).Items?[index];
    }

    // The numbers of the items are only necessary until the drawing order is complete.
    public void RemoveItems()
    {
        foreach (var box in _boxes.Values)
        {
            box.Items = null;
        }
    }

    // A box with an area of its own, for example a part of a scroll bar
    public static BoxPlacement CreateArea(PlacementOwner owner, PaintRect rect, PlacementSpace space)
    {
        var style = owner.Style;
        var units = space.Units;
        var box = new BoxPlacement(owner, units.ConvertRect(rect), space.Matrix);
        if (style is not null)
        {
            box.Borders = new BoxEdges(style.Borders, units.Scale);
            AddBorder(box, style, rect.ToPhysicalRect(), BoxSides.All, units);
        }

        return box;
    }

    // The background of a column, section or row in one cell. It has the round corners of the cell,
    // but images relate to the whole column, section or row.
    public static BoxPlacement CreateCellBackground(PlacementOwner owner, CellBackground cell, PlacementSpace space)
    {
        var units = space.Units;
        var area = cell.Area;
        var box = new BoxPlacement(owner, units.ConvertRect(PaintRect.Snap(area.PaintRect)), space.Matrix)
        {
            PositioningBounds = units.ConvertRect(PaintRect.Snap(area.PositioningRect)),
        };
        AddBorder(box, cell.Cell.Style, area.PaintRect, BoxSides.All, units);
        return box;
    }

    // The bullet of a list item, or the triangle beside a summary
    public static ShapePlacement CreateSymbol(LayoutText symbol, PhysicalRect exactRect, PlacementUnits units, PlacementMatrix? matrix)
    {
        var path = CreateSymbolPath(symbol, exactRect);
        return new ShapePlacement(
            PlacementOwner.CreateForText(symbol, symbol.Style),
            units.ConvertRect(path.FindTightBounds()),
            matrix,
            ShapePath.Create(path, units));
    }

    public static PlacementSides Convert(BoxSide side)
    {
        return side switch
        {
            BoxSide.Top => PlacementSides.Top,
            BoxSide.Right => PlacementSides.Right,
            BoxSide.Bottom => PlacementSides.Bottom,
            BoxSide.Left => PlacementSides.Left,
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The side is not defined."),
        };
    }

    private static PlacementSides Convert(BoxSides sides)
    {
        // Both types have the same numbers.
        return (PlacementSides)(int)sides;
    }

    private static ControlKind? FindControl(ControlAppearance appearance)
    {
        return appearance switch
        {
            ControlAppearance.None => null,
            ControlAppearance.Button => ControlKind.Button,
            ControlAppearance.PushButton => ControlKind.PushButton,
            ControlAppearance.ColorButton => ControlKind.ColorButton,
            ControlAppearance.CheckBox => ControlKind.CheckBox,
            ControlAppearance.RadioButton => ControlKind.RadioButton,
            ControlAppearance.ListBox => ControlKind.ListBox,
            ControlAppearance.MenuList => ControlKind.MenuList,
            ControlAppearance.MenuListButton => ControlKind.MenuListButton,
            ControlAppearance.Meter => ControlKind.Meter,
            ControlAppearance.ProgressBar => ControlKind.ProgressBar,
            ControlAppearance.SearchField => ControlKind.SearchField,
            ControlAppearance.TextField => ControlKind.TextField,
            ControlAppearance.TextArea => ControlKind.TextArea,
            ControlAppearance.Slider => ControlKind.Slider,
            ControlAppearance.SliderThumb => ControlKind.SliderThumb,
            ControlAppearance.SearchCancelButton => ControlKind.SearchCancelButton,
            ControlAppearance.SpinButton => ControlKind.SpinButton,
            ControlAppearance.CalendarButton => ControlKind.CalendarButton,
            ControlAppearance.ClockButton => ControlKind.ClockButton,
            _ => throw new ArgumentOutOfRangeException(nameof(appearance), appearance, "The appearance is not defined."),
        };
    }

    // Adds the form of the border. The rectangle is the area with the background and the border.
    private static void AddBorder(BoxPlacement box, ComputedStyle style, PhysicalRect rect, BoxSides sides, PlacementUnits units)
    {
        if (BorderPath.Find(style, rect) is { } path)
        {
            var innerShape = ShapePath.Create(path.Inner, units);
            box.BorderOutline = new BorderOutline(ShapePath.Create(path.Outer, units), innerShape, innerShape, path.LineWidth * units.Scale, Convert(path.Side));
            return;
        }

        if (!BorderShapes.HasRadius(style))
        {
            return;
        }

        var border = BorderShapes.GetBorder(style, rect, sides);
        box.CornerRadii = new BoxCorners(border.Radii, units.Scale);
        if (!border.HasRoundCurves)
        {
            var inner = BorderShapes.GetInnerBorder(style, rect, sides);
            var outerShape = ShapePath.Create(CornerOutlines.CreatePath(border), units);
            box.BorderOutline = new BorderOutline(outerShape, ShapePath.Create(CornerOutlines.CreatePath(inner), units), outerShape, 0, PlacementSides.None);
        }
    }

    private void AddToElement(LayoutNode node, BoxPlacement box)
    {
        if (node is not { Source: Element element, PseudoElement: null } || node is LayoutContainer { PartName: not null })
        {
            return;
        }

        if (!ElementBoxes.TryGetValue(element, out var boxes))
        {
            boxes = [];
            ElementBoxes.Add(element, boxes);
        }

        boxes.Add(box);
    }

    // The outer plane is that of the box around this one, and both planes lead to the place where
    // the space starts.
    private BoxPlacement Add(BoxFragment box, PhysicalOffset offset, PlaneTransform outerTransform, Plane outerPlane, PlacementSpace space)
    {
        var transform = outerTransform.Enter(box, offset);
        var plane = FindPlane(transform.Matrix, outerPlane, space);
        var placement = Create(box, offset, plane.Placement, space.Units);
        _boxes.TryAdd(new BoxKey(box, offset), placement);
        AddToElement(box.Node, placement);
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return placement;
        }

        if (!box.Children.IsEmpty)
        {
            var children = ImmutableArray.CreateBuilder<BoxPlacement>(box.Children.Length);
            foreach (var child in box.Children)
            {
                children.Add(Add(child.Fragment, offset + child.Offset, transform, plane, space));
            }

            placement.Boxes = children.MoveToImmutable();
        }

        if (!box.Lines.IsEmpty)
        {
            AddLines(new LineContext(box, offset, transform, plane, space), placement);
        }

        if (box.Table is { ColumnBoxes.IsEmpty: false } table)
        {
            AddColumns(box, table, offset, plane.Placement, space.Units);
        }

        return placement;
    }

    // Nearly all boxes are on the same plane, so they share one object for it.
    private static Plane FindPlane(Matrix4x4 matrix, Plane outerPlane, PlacementSpace space)
    {
        return matrix == outerPlane.Matrix
            ? outerPlane
            : new Plane(matrix, PlacementMatrix.Combine(space.Units.ConvertMatrix(matrix, space.Units), space.Matrix));
    }

    private static BoxPlacement Create(BoxFragment box, PhysicalOffset offset, PlacementMatrix? matrix, PlacementUnits units)
    {
        var style = box.Style;
        var rect = new PhysicalRect(offset, box.Size);
        var borderRect = rect;
        var result = new BoxPlacement(PlacementOwner.Create(box.Node, style), units.ConvertRect(rect), matrix)
        {
            Borders = new BoxEdges(box.Borders, units.Scale),
            Padding = new BoxEdges(box.Padding, units.Scale),
            Control = FindControl(style.Rare.ControlAppearance),
            IsVisible = style.Text.Visibility is CssValueKeyword.Visible && !box.IsHidden,
        };
        if (box.Table is { } table)
        {
            borderRect = style.Direction.ToPhysical(table.GridRect, box.Size).Move(offset);
        }
        else if (box.Node is LayoutFieldset)
        {
            var border = FieldsetBorder.Create(box, offset);
            borderRect = border.Rect;
            if (!border.Gap.IsEmpty)
            {
                result.BorderGap = units.ConvertRect(PaintRect.Snap(border.Gap));
            }
        }

        // A box that only exists for the layout, such as a column, does not have a background.
        var area = box.Node.IsAnonymous
            ? new BackgroundArea(borderRect, box.Borders, box.Padding)
            : BackgroundArea.Create(box, borderRect);
        AddArea(result, style, area, units);
        AddContent(result, box, rect, units);
        return result;
    }

    // Adds everything that depends on the place of the background and the border.
    private static void AddArea(BoxPlacement box, ComputedStyle style, BackgroundArea area, PlacementUnits units)
    {
        box.Sides = Convert(area.Sides);
        box.BorderBounds = units.ConvertRect(PaintRect.Snap(area.PaintRect));
        box.PositioningBounds = units.ConvertRect(PaintRect.Snap(area.PositioningRect));
        AddBorder(box, style, area.PaintRect, area.Sides, units);
    }

    private static void AddContent(BoxPlacement result, BoxFragment box, PhysicalRect rect, PlacementUnits units)
    {
        result.ContentBounds = units.ConvertRect(rect.Shrink(box.Borders + box.ScrollbarRoom + box.Padding));
        if (box.Node is LayoutReplaced { Content.Image: { } image } replaced)
        {
            result.ContentBounds = units.ConvertRect(PaintRect.Snap(ImagePlaces.Find(replaced, box, rect)));
            result.ImageUri = (image as SizedImage)?.Uri;
        }
    }

    // A column does not have a box, so its height is that of all rows.
    private void AddColumns(BoxFragment box, TableParts table, PhysicalOffset offset, PlacementMatrix? matrix, PlacementUnits units)
    {
        foreach (var column in table.ColumnBoxes)
        {
            var rect = TableBackgrounds.FindColumnRect(box, offset, column);
            var placement = new BoxPlacement(PlacementOwner.Create(column.Column, column.Column.Style), units.ConvertRect(rect), matrix);
            placement.BorderBounds = units.ConvertRect(PaintRect.Snap(rect));
            placement.PositioningBounds = placement.BorderBounds;
            AddToElement(column.Column, placement);
        }
    }

    private void AddLines(LineContext context, BoxPlacement block)
    {
        var box = context.Block;
        context.Items = new Placement?[box.Lines.Length];
        block.Items = context.Items;
        var lines = ImmutableArray.CreateBuilder<LinePlacement>();
        var i = 0;
        while (i < box.Lines.Length)
        {
            var item = box.Lines[i];
            var end = i + 1 + item.DescendantCount;
            var line = CreateLine(context, item);
            context.Items[i] = line;
            var content = new OpenElement(box.Node, null, null);
            AddItems(context, content, i + 1, end, item.Rect.Offset);
            line.Content = content.Finish();
            lines.Add(line);
            i = end;
        }

        block.Lines = lines.DrainToImmutable();
    }

    private static LinePlacement CreateLine(LineContext context, LineItem item)
    {
        var node = context.Block.Node;
        var element = PlacementOwner.CreateForText(node, item.Style);
        var owner = item.HasOwnStyle
            ? new PlacementOwner(element.Element, "::first-line", item.Style)
            : element;
        var rect = PaintRect.FromExactRect(item.Rect.Move(context.Offset));
        var units = context.Space.Units;
        var baseline = item.Baseline.ToSingle();
        var place = context.Block.Style.Direction.IsHorizontal
            ? units.ConvertPoint(new Vector2(0, rect.Top + baseline)).Y
            : units.ConvertPoint(new Vector2(rect.Right - baseline, 0)).X;
        return new LinePlacement(owner, units.ConvertRect(rect), context.Plane.Placement, place);
    }

    // Adds the items in a range. The place of the line or of the inline element around them decides
    // about the rounding of texts.
    private void AddItems(LineContext context, OpenElement parent, int start, int end, PhysicalOffset parentOffset)
    {
        // The elements around the current item that do not have an item of their own, from the
        // outer to the inner one
        var openElements = new List<OpenElement> { parent };
        var i = start;
        while (i < end)
        {
            var item = context.Block.Lines[i];
            if (item.Kind is LineItemKind.Annotation)
            {
                // The items of an annotation follow at the same level.
                i++;
                continue;
            }

            ChangeElements(context, openElements, item);
            var placement = CreateItem(context, i, parentOffset);
            context.Items![i] = placement;
            openElements[^1].Add(placement);
            i += item.DescendantCount + 1;
        }

        while (openElements.Count > 1)
        {
            CloseElement(context, openElements);
        }
    }

    // Closes the elements that do not contain an item, and opens those that do.
    private void ChangeElements(LineContext context, List<OpenElement> openElements, LineItem item)
    {
        var elements = new List<LayoutInline>();
        var parent = openElements[0].Node;
        for (LayoutNode? node = item.Node.Parent; node is not null && node != parent && item.Node != parent; node = node.Parent)
        {
            if (node is LayoutInline inline)
            {
                elements.Insert(0, inline);
            }
            else if (node is LayoutBox)
            {
                break;
            }
        }

        var count = 0;
        while (count < elements.Count && count + 1 < openElements.Count && openElements[count + 1].Node == elements[count])
        {
            count++;
        }

        while (openElements.Count > count + 1)
        {
            CloseElement(context, openElements);
        }

        for (var i = count; i < elements.Count; i++)
        {
            openElements.Add(new OpenElement(elements[i], elements[i], context.Plane.Placement));
        }
    }

    private void CloseElement(LineContext context, List<OpenElement> openElements)
    {
        var element = openElements[^1];
        openElements.RemoveAt(openElements.Count - 1);
        var placement = element.CreateBox();
        AddToElement(element.Node, placement);
        openElements[^1].Add(placement);
    }

    private Placement CreateItem(LineContext context, int index, PhysicalOffset parentOffset)
    {
        var item = context.Block.Lines[index];
        switch (item.Kind)
        {
            case LineItemKind.Text:
            case LineItemKind.GeneratedText:
                return CreateText(context, item, parentOffset);
            case LineItemKind.Box when item.Box!.IsInlineBox:
                return CreateInlineBox(context, index);
            case LineItemKind.Box:
                var box = Add(item.Box!, context.Offset + item.Rect.Offset, context.Transform, context.Plane, context.Space);
                box.IsVisible &= !item.IsHidden;
                return box;
            case LineItemKind.Line:
            case LineItemKind.Annotation:
            default:
                throw new InvalidOperationException($"The kind {item.Kind} is not possible here.");
        }
    }

    private BoxPlacement CreateInlineBox(LineContext context, int index)
    {
        var item = context.Block.Lines[index];
        var fragment = item.Box!;
        var units = context.Space.Units;
        var rect = item.Rect.Move(context.Offset);
        var box = new BoxPlacement(PlacementOwner.Create(item.Node, item.Style), units.ConvertRect(rect), context.Plane.Placement)
        {
            Borders = new BoxEdges(fragment.Borders, units.Scale),
            Padding = new BoxEdges(fragment.Padding, units.Scale),
            IsVisible = item.Style.Text.Visibility is CssValueKeyword.Visible && !item.IsHidden && !fragment.HasOnlyBlock,
        };
        AddArea(box, item.Style, _inlineAreas.Find(context.Block, context.Offset, index), units);
        box.ContentBounds = units.ConvertRect(rect.Shrink(fragment.Borders + fragment.Padding));
        AddToElement(item.Node, box);
        var content = new OpenElement(item.Node, null, null);
        AddItems(context, content, index + 1, index + 1 + item.DescendantCount, item.Rect.Offset);
        box.Content = content.Finish();
        return box;
    }

    private Placement CreateText(LineContext context, LineItem item, PhysicalOffset parentOffset)
    {
        var block = context.Block;
        var units = context.Space.Units;
        var owner = PlacementOwner.CreateForText(item.Node, item.Style);
        var position = TextPosition.Create(item, block.Style.Direction, context.Offset, parentOffset.Top);
        var isVisible = item.Style.Text.Visibility is CssValueKeyword.Visible && !item.IsHidden;
        if (item.Node is LayoutText { IsSymbolMarker: true } symbol)
        {
            var place = symbol.Style.Direction.ToPhysical(ListMarkers.GetSymbolRect(symbol.Tree, symbol), item.Rect.Size);
            return CreateSymbol(symbol, place.Move(position.Offset), context.Space.Units, context.Plane.Placement);
        }

        var content = ((LayoutBlock)block.Node).InlineContent;
        var isGenerated = item.GeneratedText is not null;
        var text = item.GeneratedText ?? content.Text;
        var characters = isGenerated
            ? new TextRange(0, text.Length)
            : item.Characters;
        Matrix3x2? lineTransform = position.IsVertical
            ? units.ConvertMatrix(position.Rotation, units)
            : null;
        var origin = position.FindBaselineStart(_fonts.GetMetrics(item.Style));
        var source = new TextSource(item.Shape, origin, units, lineTransform, text, characters);
        if (!isGenerated && item.Node is LayoutText { Source: TextNode node })
        {
            source.FindNode(node, content.Map);
        }

        return new TextPlacement(owner, units.ConvertRect(item.Rect.Move(context.Offset)), context.Plane.Placement, source) { IsVisible = isVisible };
    }

    private static PaintPath CreateSymbolPath(LayoutText symbol, PhysicalRect exactRect)
    {
        const float HalfLine = 0.5f;
        var rect = PaintRect.Snap(exactRect);
        switch (symbol.Kind)
        {
            case LayoutTextKind.Disc:
                return PaintPath.CreateEllipse(rect);
            case LayoutTextKind.Circle:
                // The line has a width of one pixel of the screen.
                var ring = new PaintPathBuilder();
                ring.Add(PaintPath.CreateEllipse(rect.Expand(HalfLine)));
                ring.Add(PaintPath.CreateEllipse(rect.Expand(-HalfLine)));
                return ring.Build().WithRule(true);
            case LayoutTextKind.Square:
                return PaintPath.CreateRectangle(rect);
            case LayoutTextKind.OpenTriangle:
            case LayoutTextKind.ClosedTriangle:
                return PaintPath.CreateLines(ListMarkers.FindTriangle(symbol, PaintRect.FromExactRect(exactRect)), true);
            default:
                throw new InvalidOperationException($"The symbol '{symbol.Kind}' is not defined.");
        }
    }

    // A box can appear at several places, for example the header of a table in columns.
    private readonly struct BoxKey : IEquatable<BoxKey>
    {
        private readonly BoxFragment _box;
        private readonly PhysicalOffset _offset;

        public BoxKey(BoxFragment box, PhysicalOffset offset)
        {
            _box = box;
            _offset = offset;
        }

        public bool Equals(BoxKey other)
        {
            return ReferenceEquals(_box, other._box) && _offset == other._offset;
        }

        public override bool Equals(object? obj)
        {
            return obj is BoxKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(RuntimeHelpers.GetHashCode(_box), _offset);
        }
    }

    // A plane with the matrix of the layout, and the one for the result
    private readonly struct Plane
    {
        public Matrix4x4 Matrix { get; }

        public PlacementMatrix? Placement { get; }

        public Plane(Matrix4x4 matrix, PlacementMatrix? placement)
        {
            Matrix = matrix;
            Placement = placement;
        }
    }

    // A block with lines
    private sealed class LineContext
    {
        public BoxFragment Block { get; }

        public PhysicalOffset Offset { get; }

        public PlaneTransform Transform { get; }

        public Plane Plane { get; }

        public PlacementSpace Space { get; }

        public Placement?[]? Items { get; set; }

        public LineContext(BoxFragment block, PhysicalOffset offset, PlaneTransform transform, Plane plane, PlacementSpace space)
        {
            Block = block;
            Offset = offset;
            Transform = transform;
            Plane = plane;
            Space = space;
        }
    }

    // A line or an inline element whose content is not complete yet
    private sealed class OpenElement
    {
        private readonly ImmutableArray<Placement>.Builder _content = ImmutableArray.CreateBuilder<Placement>();

        // The element if the layout does not have a box for it, because nothing of the element
        // itself is visible
        private readonly LayoutInline? _element;
        private readonly PlacementMatrix? _matrix;
        private RectangleF? _bounds;

        public LayoutNode Node { get; }

        public OpenElement(LayoutNode node, LayoutInline? element, PlacementMatrix? matrix)
        {
            Node = node;
            _element = element;
            _matrix = matrix;
        }

        public void Add(Placement placement)
        {
            _content.Add(placement);
            _bounds = _bounds is { } bounds
                ? RectangleF.Union(bounds, placement.Bounds)
                : placement.Bounds;
        }

        public ImmutableArray<Placement> Finish()
        {
            return _content.DrainToImmutable();
        }

        // The place of such an element is that of its content.
        public BoxPlacement CreateBox()
        {
            return new BoxPlacement(PlacementOwner.Create(_element!, _element!.Style), _bounds ?? default, _matrix)
            {
                IsVisible = _element.Style.Text.Visibility is CssValueKeyword.Visible,
                Content = Finish(),
            };
        }
    }
}
