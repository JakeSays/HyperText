using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Css.Math;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Style.Values;

// Computes a value and remembers whether the result depends on the document around the element: on the root element, on the size of the
// window, on the colors of the reader, or on the siblings. In another document, the same value would have another meaning.
internal sealed class DocumentValueContext : CssValueContext
{
    private readonly ElementValueContext _context;

    public bool DependsOnDocument { get; private set; }

    public override bool IsDark
    {
        get
        {
            DependsOnDocument = true;
            return _context.IsDark;
        }
    }

    public override int SiblingIndex
    {
        get
        {
            DependsOnDocument = true;
            return _context.SiblingIndex;
        }
    }

    public override int SiblingCount
    {
        get
        {
            DependsOnDocument = true;
            return _context.SiblingCount;
        }
    }

    public DocumentValueContext(ElementValueContext context)
    {
        _context = context;
    }

    public override double GetLengthSize(CssUnit unit)
    {
        DependsOnDocument |= unit is (>= CssUnit.Rem and <= CssUnit.Rlh) or (>= CssUnit.ViewportWidth and <= CssUnit.ContainerMaximum);
        return _context.GetLengthSize(unit);
    }

    // The word stays valid in every document, so a value with nothing else does not change.
    public override CssColor GetSystemColor(CssValueKeyword keyword)
    {
        return _context.GetSystemColor(keyword);
    }

    public override double GetRandomNumber(CssRandomKey key)
    {
        DependsOnDocument = true;
        return _context.GetRandomNumber(key);
    }

    public override string? FindAddress(CssUrlValue url)
    {
        return _context.FindAddress(url);
    }
}
