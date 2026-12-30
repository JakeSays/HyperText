// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using HyperText.Idl.Semantics;

namespace HyperText.Idl;

/// <summary>
/// A walk over the semantic model that does nothing. Override the handful of methods you care
/// about; the rest carry on descending.
/// </summary>
/// <remarks>
/// Composite nodes visit their children, leaf nodes do nothing, and an override that wants both its
/// own behavior and the descent calls the base.
///
/// **A target is never followed.** <see cref="VisitTypeReference"/> visits the reference's own
/// extended attributes and stops: the type graph is cyclic — <c>Node.ownerDocument</c> is a
/// <c>Document</c> whose <c>firstChild</c> is a <c>Node</c> — so descending into targets would not
/// terminate. Reading <see cref="TypeReference.Target"/> is the caller's decision, and its business
/// to avoid going round.
/// </remarks>
internal class SemanticVisitor : ISemanticVisitor
{
    /// <summary>
    /// Dispatches on the node's runtime type. Use this to descend into something held as a base
    /// type; the named methods are for when the static type is already known.
    /// </summary>
    public void Visit(Symbol node)
    {
        switch (node)
        {
            case InterfaceDefinition n:
                VisitInterface(n);
                break;
            case MixinDefinition n:
                VisitMixin(n);
                break;
            case DictionaryDefinition n:
                VisitDictionary(n);
                break;
            case EnumDefinition n:
                VisitEnum(n);
                break;
            case CallbackDefinition n:
                VisitCallback(n);
                break;
            case CallbackInterfaceDefinition n:
                VisitCallbackInterface(n);
                break;
            case NamespaceDefinition n:
                VisitNamespace(n);
                break;

            case ConstantDefinition n:
                VisitConstant(n);
                break;
            case AttributeDefinition n:
                VisitAttribute(n);
                break;
            case OperationDefinition n:
                VisitOperation(n);
                break;
            case ConstructorDefinition n:
                VisitConstructor(n);
                break;
            case StringifierDefinition n:
                VisitStringifier(n);
                break;
            case IterableDefinition n:
                VisitIterable(n);
                break;
            case AsyncIterableDefinition n:
                VisitAsyncIterable(n);
                break;
            case MaplikeDefinition n:
                VisitMaplike(n);
                break;
            case SetlikeDefinition n:
                VisitSetlike(n);
                break;
            case DictionaryMemberDefinition n:
                VisitDictionaryMember(n);
                break;
            case ParameterDefinition n:
                VisitParameter(n);
                break;

            case TypeReference n:
                VisitTypeReference(n);
                break;
            case Sequence n:
                VisitSequence(n);
                break;
            case AsyncSequence n:
                VisitAsyncSequence(n);
                break;
            case FrozenArray n:
                VisitFrozenArray(n);
                break;
            case ObservableArray n:
                VisitObservableArray(n);
                break;
            case Promise n:
                VisitPromise(n);
                break;
            case Record n:
                VisitRecord(n);
                break;
            case Union n:
                VisitUnion(n);
                break;

            case SignedOctet n:
                VisitSignedOctet(n);
                break;
            case Octet n:
                VisitOctet(n);
                break;
            case Short n:
                VisitShort(n);
                break;
            case UnsignedShort n:
                VisitUnsignedShort(n);
                break;
            case Long n:
                VisitLong(n);
                break;
            case UnsignedLong n:
                VisitUnsignedLong(n);
                break;
            case LongLong n:
                VisitLongLong(n);
                break;
            case UnsignedLongLong n:
                VisitUnsignedLongLong(n);
                break;
            case Float32 n:
                VisitFloat32(n);
                break;
            case UnrestrictedFloat32 n:
                VisitUnrestrictedFloat32(n);
                break;
            case Float64 n:
                VisitFloat64(n);
                break;
            case UnrestrictedFloat64 n:
                VisitUnrestrictedFloat64(n);
                break;
            case Bool n:
                VisitBool(n);
                break;
            case BigInt n:
                VisitBigInt(n);
                break;
            case ByteString n:
                VisitByteString(n);
                break;
            case DomString n:
                VisitDomString(n);
                break;
            case UsvString n:
                VisitUsvString(n);
                break;
            case ObjectRef n:
                VisitObjectRef(n);
                break;
            case JavaScriptSymbol n:
                VisitJavaScriptSymbol(n);
                break;
            case Undefined n:
                VisitUndefined(n);
                break;
            case Any n:
                VisitAny(n);
                break;

            case ArrayBuffer n:
                VisitArrayBuffer(n);
                break;
            case SharedArrayBuffer n:
                VisitSharedArrayBuffer(n);
                break;
            case DataView n:
                VisitDataView(n);
                break;
            case Int8Array n:
                VisitInt8Array(n);
                break;
            case Int16Array n:
                VisitInt16Array(n);
                break;
            case Int32Array n:
                VisitInt32Array(n);
                break;
            case Uint8Array n:
                VisitUint8Array(n);
                break;
            case Uint16Array n:
                VisitUint16Array(n);
                break;
            case Uint32Array n:
                VisitUint32Array(n);
                break;
            case Uint8ClampedArray n:
                VisitUint8ClampedArray(n);
                break;
            case BigInt64Array n:
                VisitBigInt64Array(n);
                break;
            case BigUint64Array n:
                VisitBigUint64Array(n);
                break;
            case Float16Array n:
                VisitFloat16Array(n);
                break;
            case Float32Array n:
                VisitFloat32Array(n);
                break;
            case Float64Array n:
                VisitFloat64Array(n);
                break;

            case BooleanConstant n:
                VisitBooleanConstant(n);
                break;
            case IntegerConstant n:
                VisitIntegerConstant(n);
                break;
            case FloatConstant n:
                VisitFloatConstant(n);
                break;
            case StringConstant n:
                VisitStringConstant(n);
                break;
            case EmptySequenceConstant n:
                VisitEmptySequenceConstant(n);
                break;
            case EmptyDictionaryConstant n:
                VisitEmptyDictionaryConstant(n);
                break;
            case NullConstant n:
                VisitNullConstant(n);
                break;
            case UndefinedConstant n:
                VisitUndefinedConstant(n);
                break;

            case ExtendedAttributeNoArgs n:
                VisitExtendedAttributeNoArgs(n);
                break;
            case ExtendedAttributeArgList n:
                VisitExtendedAttributeArgList(n);
                break;
            case ExtendedAttributeIdent n:
                VisitExtendedAttributeIdent(n);
                break;
            case ExtendedAttributeString n:
                VisitExtendedAttributeString(n);
                break;
            case ExtendedAttributeInteger n:
                VisitExtendedAttributeInteger(n);
                break;
            case ExtendedAttributeDecimal n:
                VisitExtendedAttributeDecimal(n);
                break;
            case ExtendedAttributeWildcard n:
                VisitExtendedAttributeWildcard(n);
                break;
            case ExtendedAttributeIdentList n:
                VisitExtendedAttributeIdentList(n);
                break;
            case ExtendedAttributeIntegerList n:
                VisitExtendedAttributeIntegerList(n);
                break;
            case ExtendedAttributeNamedArgList n:
                VisitExtendedAttributeNamedArgList(n);
                break;
        }
    }

    // ---- definitions ---------------------------------------------------------------------------

    public virtual void VisitCompilation(Compilation node)
    {
        foreach (var definition in node.Definitions)
        {
            Visit(definition);
        }

        foreach (var mixin in node.Mixins)
        {
            VisitMixin(mixin);
        }

        foreach (var declaration in node.Namespaces)
        {
            VisitNamespace(declaration);
        }
    }

    public virtual void VisitInterface(InterfaceDefinition node)
    {
        VisitAll(node.ExtendedAttributes);
        VisitIfPresent(node.Inherits);
        VisitAll(node.Members);
    }

    public virtual void VisitMixin(MixinDefinition node)
    {
        VisitAll(node.ExtendedAttributes);
        VisitAll(node.Members);
    }

    public virtual void VisitDictionary(DictionaryDefinition node)
    {
        VisitAll(node.ExtendedAttributes);
        VisitIfPresent(node.Inherits);

        foreach (var member in node.Members)
        {
            VisitDictionaryMember(member);
        }
    }

    public virtual void VisitEnum(EnumDefinition node)
    {
        VisitAll(node.ExtendedAttributes);

        foreach (var value in node.Values)
        {
            Visit(value);
        }
    }

    public virtual void VisitCallback(CallbackDefinition node)
    {
        VisitAll(node.ExtendedAttributes);
        VisitTypeReference(node.ReturnType);
        VisitAll(node.Parameters);
    }

    public virtual void VisitCallbackInterface(CallbackInterfaceDefinition node)
    {
        VisitAll(node.ExtendedAttributes);
        VisitAll(node.Members);
    }

    public virtual void VisitNamespace(NamespaceDefinition node)
    {
        VisitAll(node.ExtendedAttributes);
        VisitAll(node.Members);
    }

    // ---- members -------------------------------------------------------------------------------

    public virtual void VisitConstant(ConstantDefinition node)
    {
        VisitAll(node.ExtendedAttributes);
        VisitTypeReference(node.Type);
        Visit(node.Value);
    }

    public virtual void VisitAttribute(AttributeDefinition node)
    {
        VisitAll(node.ExtendedAttributes);
        VisitTypeReference(node.Type);
    }

    public virtual void VisitOperation(OperationDefinition node)
    {
        VisitAll(node.ExtendedAttributes);
        VisitTypeReference(node.ReturnType);
        VisitAll(node.Parameters);
    }

    public virtual void VisitConstructor(ConstructorDefinition node)
    {
        VisitAll(node.ExtendedAttributes);
        VisitAll(node.Parameters);
    }

    public virtual void VisitStringifier(StringifierDefinition node) =>
        VisitAll(node.ExtendedAttributes);

    public virtual void VisitIterable(IterableDefinition node)
    {
        VisitAll(node.ExtendedAttributes);
        VisitIfPresent(node.KeyType);
        VisitTypeReference(node.ValueType);
    }

    public virtual void VisitAsyncIterable(AsyncIterableDefinition node)
    {
        VisitAll(node.ExtendedAttributes);
        VisitIfPresent(node.KeyType);
        VisitTypeReference(node.ValueType);

        if (node.HasParameterList)
        {
            VisitAll(node.Parameters);
        }
    }

    public virtual void VisitMaplike(MaplikeDefinition node)
    {
        VisitAll(node.ExtendedAttributes);
        VisitTypeReference(node.KeyType);
        VisitTypeReference(node.ValueType);
    }

    public virtual void VisitSetlike(SetlikeDefinition node)
    {
        VisitAll(node.ExtendedAttributes);
        VisitTypeReference(node.ValueType);
    }

    public virtual void VisitDictionaryMember(DictionaryMemberDefinition node)
    {
        VisitAll(node.ExtendedAttributes);
        VisitTypeReference(node.Type);
        VisitIfPresent(node.Default);
    }

    public virtual void VisitParameter(ParameterDefinition node)
    {
        VisitAll(node.ExtendedAttributes);
        VisitTypeReference(node.Type);
        VisitIfPresent(node.Default);
    }

    // ---- types ---------------------------------------------------------------------------------

    /// <summary>
    /// Visits the extended attributes written at this use site and stops. Following
    /// <see cref="TypeReference.Target"/> would not terminate — see the note on the class.
    /// </summary>
    public virtual void VisitTypeReference(TypeReference node) => VisitAll(node.ExtendedAttributes);

    public virtual void VisitSequence(Sequence node) => VisitTypeReference(node.ElementType);

    public virtual void VisitAsyncSequence(AsyncSequence node) =>
        VisitTypeReference(node.ElementType);

    public virtual void VisitFrozenArray(FrozenArray node) => VisitTypeReference(node.ElementType);

    public virtual void VisitObservableArray(ObservableArray node) =>
        VisitTypeReference(node.ElementType);

    public virtual void VisitPromise(Promise node) => VisitTypeReference(node.ResultType);

    public virtual void VisitRecord(Record node)
    {
        VisitTypeReference(node.KeyType);
        VisitTypeReference(node.ValueType);
    }

    public virtual void VisitUnion(Union node)
    {
        foreach (var member in node.MemberTypes)
        {
            VisitTypeReference(member);
        }
    }

    public virtual void VisitSignedOctet(SignedOctet node)
    {
    }

    public virtual void VisitOctet(Octet node)
    {
    }

    public virtual void VisitShort(Short node)
    {
    }

    public virtual void VisitUnsignedShort(UnsignedShort node)
    {
    }

    public virtual void VisitLong(Long node)
    {
    }

    public virtual void VisitUnsignedLong(UnsignedLong node)
    {
    }

    public virtual void VisitLongLong(LongLong node)
    {
    }

    public virtual void VisitUnsignedLongLong(UnsignedLongLong node)
    {
    }

    public virtual void VisitFloat32(Float32 node)
    {
    }

    public virtual void VisitUnrestrictedFloat32(UnrestrictedFloat32 node)
    {
    }

    public virtual void VisitFloat64(Float64 node)
    {
    }

    public virtual void VisitUnrestrictedFloat64(UnrestrictedFloat64 node)
    {
    }

    public virtual void VisitBool(Bool node)
    {
    }

    public virtual void VisitBigInt(BigInt node)
    {
    }

    public virtual void VisitByteString(ByteString node)
    {
    }

    public virtual void VisitDomString(DomString node)
    {
    }

    public virtual void VisitUsvString(UsvString node)
    {
    }

    public virtual void VisitObjectRef(ObjectRef node)
    {
    }

    public virtual void VisitJavaScriptSymbol(JavaScriptSymbol node)
    {
    }

    public virtual void VisitUndefined(Undefined node)
    {
    }

    public virtual void VisitAny(Any node)
    {
    }

    public virtual void VisitArrayBuffer(ArrayBuffer node)
    {
    }

    public virtual void VisitSharedArrayBuffer(SharedArrayBuffer node)
    {
    }

    public virtual void VisitDataView(DataView node)
    {
    }

    public virtual void VisitInt8Array(Int8Array node)
    {
    }

    public virtual void VisitInt16Array(Int16Array node)
    {
    }

    public virtual void VisitInt32Array(Int32Array node)
    {
    }

    public virtual void VisitUint8Array(Uint8Array node)
    {
    }

    public virtual void VisitUint16Array(Uint16Array node)
    {
    }

    public virtual void VisitUint32Array(Uint32Array node)
    {
    }

    public virtual void VisitUint8ClampedArray(Uint8ClampedArray node)
    {
    }

    public virtual void VisitBigInt64Array(BigInt64Array node)
    {
    }

    public virtual void VisitBigUint64Array(BigUint64Array node)
    {
    }

    public virtual void VisitFloat16Array(Float16Array node)
    {
    }

    public virtual void VisitFloat32Array(Float32Array node)
    {
    }

    public virtual void VisitFloat64Array(Float64Array node)
    {
    }

    // ---- constants -----------------------------------------------------------------------------

    public virtual void VisitBooleanConstant(BooleanConstant node)
    {
    }

    public virtual void VisitIntegerConstant(IntegerConstant node)
    {
    }

    public virtual void VisitFloatConstant(FloatConstant node)
    {
    }

    public virtual void VisitStringConstant(StringConstant node)
    {
    }

    public virtual void VisitEmptySequenceConstant(EmptySequenceConstant node)
    {
    }

    public virtual void VisitEmptyDictionaryConstant(EmptyDictionaryConstant node)
    {
    }

    public virtual void VisitNullConstant(NullConstant node)
    {
    }

    public virtual void VisitUndefinedConstant(UndefinedConstant node)
    {
    }

    // ---- extended attributes -------------------------------------------------------------------

    public virtual void VisitExtendedAttributeNoArgs(ExtendedAttributeNoArgs node)
    {
    }

    public virtual void VisitExtendedAttributeArgList(ExtendedAttributeArgList node) =>
        VisitAll(node.Parameters);

    public virtual void VisitExtendedAttributeIdent(ExtendedAttributeIdent node)
    {
    }

    public virtual void VisitExtendedAttributeString(ExtendedAttributeString node)
    {
    }

    public virtual void VisitExtendedAttributeInteger(ExtendedAttributeInteger node) =>
        Visit(node.Value);

    public virtual void VisitExtendedAttributeDecimal(ExtendedAttributeDecimal node) =>
        Visit(node.Value);

    public virtual void VisitExtendedAttributeWildcard(ExtendedAttributeWildcard node)
    {
    }

    public virtual void VisitExtendedAttributeIdentList(ExtendedAttributeIdentList node)
    {
    }

    public virtual void VisitExtendedAttributeIntegerList(ExtendedAttributeIntegerList node) =>
        VisitAll(node.Values);

    public virtual void VisitExtendedAttributeNamedArgList(ExtendedAttributeNamedArgList node) =>
        VisitAll(node.Parameters);

    // ---- plumbing ------------------------------------------------------------------------------

    private void VisitAll(ExtendedAttributeList attributes) => VisitAll(attributes.Attributes);

    private void VisitAll<T>(ImmutableArray<T> nodes)
        where T : Symbol
    {
        if (nodes.IsDefaultOrEmpty)
        {
            return;
        }

        foreach (var node in nodes)
        {
            Visit(node);
        }
    }

    private void VisitIfPresent(Symbol? node)
    {
        if (node is not null)
        {
            Visit(node);
        }
    }
}
