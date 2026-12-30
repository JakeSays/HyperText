namespace HyperText.Css.Selectors;

// The comparison of an attribute selector.
internal enum CssAttributeMatch : byte
{
    // "[a]"
    Exists,

    // "[a=b]"
    Equal,

    // "[a~=b]": one of the words, which are separated by white space.
    Word,

    // "[a|=b]": the whole value, or its start if a hyphen follows.
    Hyphen,

    // "[a^=b]"
    Start,

    // "[a$=b]"
    End,

    // "[a*=b]"
    Substring,
}
