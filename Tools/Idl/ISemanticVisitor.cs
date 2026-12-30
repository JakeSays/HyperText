// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using HyperText.Idl.Semantics;

namespace HyperText.Idl;

/// <summary>
/// One method per concrete node in the semantic model. Implement this to be told about everything;
/// derive from <see cref="SemanticVisitor"/> instead to override only what you care about.
/// </summary>
/// <remarks>
/// The type leaves are listed individually rather than by family because that is how the model
/// holds them — <c>long</c> and <c>unsigned long long</c> are different classes, and a generator
/// emitting C++ needs to tell them apart. A visitor that does not care can derive from
/// <see cref="SemanticVisitor"/> and override the family it wants by hand.
/// </remarks>
internal interface ISemanticVisitor
{
    public void VisitCompilation(Compilation node);

    // ---- definitions ---------------------------------------------------------------------------

    public void VisitInterface(InterfaceDefinition node);

    public void VisitMixin(MixinDefinition node);

    public void VisitDictionary(DictionaryDefinition node);

    public void VisitEnum(EnumDefinition node);

    public void VisitCallback(CallbackDefinition node);

    public void VisitCallbackInterface(CallbackInterfaceDefinition node);

    public void VisitNamespace(NamespaceDefinition node);

    // ---- members -------------------------------------------------------------------------------

    public void VisitConstant(ConstantDefinition node);

    public void VisitAttribute(AttributeDefinition node);

    public void VisitOperation(OperationDefinition node);

    public void VisitConstructor(ConstructorDefinition node);

    public void VisitStringifier(StringifierDefinition node);

    public void VisitIterable(IterableDefinition node);

    public void VisitAsyncIterable(AsyncIterableDefinition node);

    public void VisitMaplike(MaplikeDefinition node);

    public void VisitSetlike(SetlikeDefinition node);

    public void VisitDictionaryMember(DictionaryMemberDefinition node);

    public void VisitParameter(ParameterDefinition node);

    // ---- types ---------------------------------------------------------------------------------

    public void VisitTypeReference(TypeReference node);

    public void VisitSequence(Sequence node);

    public void VisitAsyncSequence(AsyncSequence node);

    public void VisitFrozenArray(FrozenArray node);

    public void VisitObservableArray(ObservableArray node);

    public void VisitPromise(Promise node);

    public void VisitRecord(Record node);

    public void VisitUnion(Union node);

    public void VisitSignedOctet(SignedOctet node);

    public void VisitOctet(Octet node);

    public void VisitShort(Short node);

    public void VisitUnsignedShort(UnsignedShort node);

    public void VisitLong(Long node);

    public void VisitUnsignedLong(UnsignedLong node);

    public void VisitLongLong(LongLong node);

    public void VisitUnsignedLongLong(UnsignedLongLong node);

    public void VisitFloat32(Float32 node);

    public void VisitUnrestrictedFloat32(UnrestrictedFloat32 node);

    public void VisitFloat64(Float64 node);

    public void VisitUnrestrictedFloat64(UnrestrictedFloat64 node);

    public void VisitBool(Bool node);

    public void VisitBigInt(BigInt node);

    public void VisitByteString(ByteString node);

    public void VisitDomString(DomString node);

    public void VisitUsvString(UsvString node);

    public void VisitObjectRef(ObjectRef node);

    public void VisitJavaScriptSymbol(JavaScriptSymbol node);

    public void VisitUndefined(Undefined node);

    public void VisitAny(Any node);

    public void VisitArrayBuffer(ArrayBuffer node);

    public void VisitSharedArrayBuffer(SharedArrayBuffer node);

    public void VisitDataView(DataView node);

    public void VisitInt8Array(Int8Array node);

    public void VisitInt16Array(Int16Array node);

    public void VisitInt32Array(Int32Array node);

    public void VisitUint8Array(Uint8Array node);

    public void VisitUint16Array(Uint16Array node);

    public void VisitUint32Array(Uint32Array node);

    public void VisitUint8ClampedArray(Uint8ClampedArray node);

    public void VisitBigInt64Array(BigInt64Array node);

    public void VisitBigUint64Array(BigUint64Array node);

    public void VisitFloat16Array(Float16Array node);

    public void VisitFloat32Array(Float32Array node);

    public void VisitFloat64Array(Float64Array node);

    // ---- constants -----------------------------------------------------------------------------

    public void VisitBooleanConstant(BooleanConstant node);

    public void VisitIntegerConstant(IntegerConstant node);

    public void VisitFloatConstant(FloatConstant node);

    public void VisitStringConstant(StringConstant node);

    public void VisitEmptySequenceConstant(EmptySequenceConstant node);

    public void VisitEmptyDictionaryConstant(EmptyDictionaryConstant node);

    public void VisitNullConstant(NullConstant node);

    public void VisitUndefinedConstant(UndefinedConstant node);

    // ---- extended attributes -------------------------------------------------------------------

    public void VisitExtendedAttributeNoArgs(ExtendedAttributeNoArgs node);

    public void VisitExtendedAttributeArgList(ExtendedAttributeArgList node);

    public void VisitExtendedAttributeIdent(ExtendedAttributeIdent node);

    public void VisitExtendedAttributeString(ExtendedAttributeString node);

    public void VisitExtendedAttributeInteger(ExtendedAttributeInteger node);

    public void VisitExtendedAttributeDecimal(ExtendedAttributeDecimal node);

    public void VisitExtendedAttributeWildcard(ExtendedAttributeWildcard node);

    public void VisitExtendedAttributeIdentList(ExtendedAttributeIdentList node);

    public void VisitExtendedAttributeIntegerList(ExtendedAttributeIntegerList node);

    public void VisitExtendedAttributeNamedArgList(ExtendedAttributeNamedArgList node);
}
