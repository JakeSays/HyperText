// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Numerics;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Layers;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Planes;

// The way from the plane of a box to that of a container. Usually, a transformed box is a flat
// picture in the plane of its parent. With the properties "perspective" and "transform-style" of
// the parent, the box can also be anywhere else in space. Only the direct children of the parent do
// this.
internal sealed class PlaneTransform
{
    // The container itself
    public static readonly PlaneTransform Container = new(null, Matrix4x4.Identity);

    private readonly LayoutNode? _node;

    // For the children of the box, or null if all of them are in the plane
    private Matrix4x4? _perspective;

    // From the plane of the box to that of the container. The result can be in front of the
    // container or behind it.
    public Matrix4x4 Matrix { get; }

    // The same after the depth is removed
    public Matrix4x4 FlatMatrix => Flatten(Matrix);

    // Whether the box is not drawn on the plane of its parent.
    public bool HasOwnPlane { get; private set; }

    // Whether the children of the box are in the same space as the box itself.
    public bool SharesSpace { get; private set; }

    // Whether this is the case for the parent of the box.
    public bool IsInSharedSpace { get; private set; }

    // Whether the box turns its back to the user, and the style hides it then.
    public bool IsHidden { get; private set; }

    // Whether a transformation removes one of the dimensions. Nothing in the box is visible then,
    // even if the missing dimension is the depth.
    public bool IsSingular { get; private set; }

    private PlaneTransform(LayoutNode? node, Matrix4x4 matrix)
    {
        _node = node;
        Matrix = matrix;
    }

    // From the plane of a box to that of the box around it. Everything outside of them does not
    // count. Both offsets start at the same place.
    public static Matrix4x4 FindMatrix(BoxFragment parent, PhysicalOffset parentOffset, BoxFragment box, PhysicalOffset offset)
    {
        return Container.Enter(parent, parentOffset).StartFromPlane().Enter(box, offset).Matrix;
    }

    // Projects everything onto the plane where the depth is zero.
    public static Matrix4x4 Flatten(Matrix4x4 matrix)
    {
        matrix.M13 = 0;
        matrix.M23 = 0;
        matrix.M43 = 0;
        matrix.M31 = 0;
        matrix.M32 = 0;
        matrix.M33 = 1;
        matrix.M34 = 0;
        return matrix;
    }

    // The way for a box inside of this one. The offset starts at the same place as that of this
    // one.
    public PlaneTransform Enter(BoxFragment box, PhysicalOffset offset)
    {
        var node = box.Node;
        if (node.IsAnonymous)
        {
            return this;
        }

        if (node is not LayoutBox)
        {
            return Enter(node);
        }

        var style = node.Style;
        var isDirect = FindParent(node) == _node;
        var isInSharedSpace = isDirect && SharesSpace;
        var sharesSpace = StackingRules.SharesSpace(style);
        var hasHiddenBack = StackingRules.HasHiddenBack(style);
        var hasOwnPlane = sharesSpace || hasHiddenBack || StackingRules.HasTransform(style) || WillChange.ContainsTransform(style);
        var hasPerspective = StackingRules.HasPerspective(style);
        if (!hasOwnPlane && !hasPerspective)
        {
            return Enter(node);
        }

        var matrix = Matrix;
        var isHidden = IsHidden;
        var isSingular = IsSingular;
        if (hasOwnPlane)
        {
            var origin = isInSharedSpace
                ? Matrix
                : FlatMatrix;
            if (isDirect && _perspective is { } perspective)
            {
                origin = perspective * origin;
            }

            var ownMatrix = TransformFactory.Create(box, offset);
            isSingular |= ownMatrix.GetDeterminant() == 0;
            matrix = ownMatrix * origin;

            // A box in space does not disappear together with the box around it.
            var isIndependent = sharesSpace || isInSharedSpace || TransformFactory.UsesDepth(style);
            isHidden = hasHiddenBack
                ? ShowsBack(matrix)
                : IsHidden && !isIndependent;
        }

        return new PlaneTransform(node, matrix)
        {
            _perspective = hasPerspective
                ? TransformFactory.CreateForChildren(style, new PhysicalRect(offset, box.Size))
                : null,
            HasOwnPlane = hasOwnPlane,
            SharesSpace = sharesSpace,
            IsInSharedSpace = isInSharedSpace,
            IsHidden = isHidden,
            IsSingular = isSingular,
        };
    }

    // The way for an element that does not have a plane of its own
    public PlaneTransform Enter(LayoutNode node)
    {
        // Most pages are completely flat, and one object is enough for all of their boxes.
        return HasOwnPlane || SharesSpace || _perspective is not null
            ? new PlaneTransform(node, Matrix)
            {
                IsHidden = IsHidden,
                IsSingular = IsSingular,
            }
            : this;
    }

    // The same box, if its own plane is the container.
    public PlaneTransform StartFromPlane()
    {
        return Matrix.IsIdentity && !SharesSpace
            ? this
            : new PlaneTransform(_node, Matrix4x4.Identity)
            {
                _perspective = _perspective,
                IsHidden = IsHidden,
                IsSingular = IsSingular,
            };
    }

    // From the plane of the box to that of another one with the same container, or the identity if
    // the user looks at the edge of the other plane.
    public Matrix4x4 FindMatrixTo(PlaneTransform other)
    {
        return ReferenceEquals(this, other) || !Matrix4x4.Invert(other.FlatMatrix, out var inverse)
            ? Matrix4x4.Identity
            : FlatMatrix * inverse;
    }

    // The element around a box. The layout can insert others between them.
    private static LayoutNode? FindParent(LayoutNode node)
    {
        var parent = node.Parent;
        while (parent is { IsAnonymous: true })
        {
            parent = parent.Parent;
        }

        return parent;
    }

    // Whether the front of a plane points away from the user. This follows from one number of the
    // inverted matrix.
    private static bool ShowsBack(Matrix4x4 matrix)
    {
        const double Tolerance = 1e-8;
        double determinant = matrix.GetDeterminant();
        var minor = ((double)matrix.M11 * ((matrix.M22 * matrix.M44) - (matrix.M24 * matrix.M42)))
            - ((double)matrix.M12 * ((matrix.M21 * matrix.M44) - (matrix.M24 * matrix.M41)))
            + ((double)matrix.M14 * ((matrix.M21 * matrix.M42) - (matrix.M22 * matrix.M41)));
        return minor * determinant < -Tolerance;
    }
}
