using System;
using System.Text;
using HyperText.Dom.Addresses;
using HyperText.Dom.Elements;

namespace HyperText.Dom;

// Where the document comes from, which decides the meaning of its relative addresses.
public sealed partial class Document
{
    private const string BlankAddress = "about:blank";

    private WebAddress _address = WebAddress.Parse(BlankAddress)!;

    // The result of the last search for a "base" element, and the number of changes at that time.
    private WebAddress? _baseAddress;
    private long _baseChangeCount;

    /// <summary>
    /// The address that the document comes from, or <c>about:blank</c>. It only has an effect on the meaning of relative
    /// addresses, because the document does not load anything.
    /// </summary>
    /// <exception cref="ArgumentException">The new value is not an absolute address.</exception>
    public string Address
    {
        get => _address.Href;
        set
        {
            _address = WebAddress.Parse(value) ?? throw new ArgumentException($"'{value}' is not an absolute address.", nameof(value));
            _baseAddress = null;
        }
    }

    /// <summary>
    /// The encoding that the markup had in its file. Addresses in web pages with an old encoding depend on it.
    /// </summary>
    public Encoding Encoding { get; set; } = Encoding.UTF8;

    // Whether Hebrew text already has the order of the screen. Only this old encoding is like that, and its variant with "-I" at the end is not.
    internal bool IsVisuallyOrdered => Encoding.WebName.Equals("ISO-8859-8", StringComparison.OrdinalIgnoreCase);

    // The result is null if the text is not an address, or if it is relative and the document lacks an address.
    internal WebAddress? ResolveAddress(string text)
    {
        return WebAddress.Parse(text, GetBaseAddress(), Encoding);
    }

    // For the "base" element itself.
    internal WebAddress? ResolveAddressWithoutBaseElement(string text)
    {
        return WebAddress.Parse(text, _address, Encoding);
    }

    // The window that the first "base" element with a target chooses for all links and forms, or null.
    internal string? FindDefaultTarget()
    {
        foreach (var node in Descendants)
        {
            if (node is BaseElement element && element.GetAttribute(HtmlAttribute.Target) is { } target)
            {
                return target;
            }
        }

        return null;
    }

    // The first "base" element with an address counts, even if that is not valid.
    internal WebAddress GetBaseAddress()
    {
        if (_baseAddress is not null && _baseChangeCount == ChangeCount)
        {
            return _baseAddress;
        }

        _baseAddress = _address;
        _baseChangeCount = ChangeCount;
        foreach (var node in Descendants)
        {
            if (node is not BaseElement element || element.GetAttribute(HtmlAttribute.Href) is not { } text)
            {
                continue;
            }

            var address = ResolveAddressWithoutBaseElement(text);
            if (address?.Scheme is not (null or "data" or "javascript"))
            {
                _baseAddress = address;
            }

            break;
        }

        return _baseAddress;
    }
}
