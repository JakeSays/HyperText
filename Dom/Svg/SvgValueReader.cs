namespace HyperText.Dom.Svg;

// Reads one value of a list. The result tells whether there is one at the position of the reader.
internal delegate bool SvgValueReader<TValue>(ref SvgReader reader, out TValue value);
