using System;
using System.Collections.Generic;
using System.Threading;
using HyperText.Dom;

namespace HyperText.Parsing;

// Reads XML by the rules of XML 1.0 (Fifth Edition). The methods that return a bool return false
// after an error or at a limit, and nothing more is read then.
internal sealed partial class XmlMarkupReader
{
    private const int TokensPerCancellationCheck = 256;

    private readonly XmlParserOptions _options;
    private readonly XmlTreeBuilder _builder;
    private readonly XmlDeclarations _declarations = new();
    private readonly SharedStrings _names = new();
    private readonly XmlInput _markup;

    // The inputs around the current one. The first one is the markup.
    private readonly Stack<XmlInput> _outerInputs = new();

    private XmlInput _input;
    private long _expandedLength;
    private XmlParseOutcome _outcome;

    // The first error, which only stops the reader if the outcome says so.
    public XmlParseError? Error { get; private set; }

    // Whether the current place is not inside of the root element. A fragment does not have one.
    private bool IsOutside => _builder.OpenElementCount == 0 && !_builder.IsFragment;

    public XmlMarkupReader(string markup, XmlParserOptions options, XmlTreeBuilder builder)
    {
        _options = options;
        _builder = builder;

        // XML does not distinguish these kinds of line ends.
        var normalizedMarkup = markup.Contains('\r')
            ? markup.Replace("\r\n", "\n").Replace('\r', '\n')
            : markup;
        _markup = new XmlInput(normalizedMarkup);
        _input = _markup;
    }

    public XmlParseOutcome Read(CancellationToken cancellationToken)
    {
        if (_builder.IsFragment || ReadXmlDeclaration())
        {
            ReadAll(cancellationToken);
        }

        _builder.Finish();
        return _outcome;
    }

    private void ReadAll(CancellationToken cancellationToken)
    {
        var tokenCount = 0L;
        while (true)
        {
            if (tokenCount % TokensPerCancellationCheck == 0 && cancellationToken.IsCancellationRequested)
            {
                _outcome = XmlParseOutcome.Canceled;
                return;
            }

            if (_input.IsAtEnd)
            {
                if (_outerInputs.Count == 0)
                {
                    CheckEnd();
                    return;
                }

                if (!EndContentEntity())
                {
                    return;
                }
            }
            else if (!ReadNext())
            {
                return;
            }

            if (_builder.NamespaceError is { } message)
            {
                Error ??= CreateError(message);
            }

            if (_builder.NodeCount >= _options.MaximumNodeCount)
            {
                _outcome = XmlParseOutcome.NodeLimitReached;
                return;
            }

            tokenCount++;
        }
    }

    private bool ReadNext()
    {
        return _input.Current switch
        {
            '<' => ReadMarkup(),
            '&' => ReadContentReference(),
            _ => ReadText(),
        };
    }

    private bool ReadMarkup()
    {
        if (_input.StartsWith("</"))
        {
            return ReadEndTag();
        }

        if (_input.SkipText("<!--"))
        {
            if (!ReadComment(out var data))
            {
                return false;
            }

            _builder.AddComment(data);
            return true;
        }

        if (_input.SkipText("<?"))
        {
            if (!ReadInstruction(out var target, out var data))
            {
                return false;
            }

            _builder.AddInstruction(target, data);
            return true;
        }

        if (_input.SkipText("<![CDATA["))
        {
            return ReadCDataSection();
        }

        return _input.SkipText("<!DOCTYPE")
            ? ReadDoctype()
            : ReadStartTag();
    }

    private bool ReadText()
    {
        if (IsOutside)
        {
            return _input.SkipWhiteSpace() || Fail("There is text outside of the root element.");
        }

        var rest = _input.Rest;
        var length = rest.IndexOfAny('<', '&');
        var text = length < 0
            ? rest
            : rest[..length];
        var mark = text.IndexOf("]]>");
        if (mark >= 0)
        {
            _builder.AddText(_input.Read(mark));
            return Fail("The characters ']]>' are only possible at the end of a CDATA section.");
        }

        _builder.AddText(_input.Read(text.Length));
        return true;
    }

    private bool ReadCDataSection()
    {
        if (IsOutside)
        {
            return Fail("There is a CDATA section outside of the root element.");
        }

        if (!ReadUntil("]]>", "The CDATA section does not end.", out var data))
        {
            return false;
        }

        _builder.AddCDataSection(data);
        return true;
    }

    private bool ReadComment(out string data)
    {
        if (!ReadUntil("--", "The comment does not end.", out data))
        {
            return false;
        }

        return _input.SkipText(">") || Fail("A comment must not contain '--'.");
    }

    private bool ReadInstruction(out string target, out string data)
    {
        target = _names.GetSharedString(_input.ReadName());
        data = "";
        if (target is "")
        {
            return Fail("A processing instruction needs a name directly after the question mark.");
        }

        if (target.Equals("xml", StringComparison.OrdinalIgnoreCase))
        {
            return Fail("An XML declaration is only possible at the start of a document.");
        }

        if (target.Contains(':'))
        {
            _builder.ReportNamespaceError($"The name '{target}' of the processing instruction contains a colon.");
        }

        if (_input.SkipText("?>"))
        {
            return true;
        }

        if (!RequireWhiteSpace())
        {
            return false;
        }

        return ReadUntil("?>", "The processing instruction does not end.", out data);
    }

    // The end mark is read too, but is not a part of the result.
    private bool ReadUntil(string endMark, string message, out string text)
    {
        var length = _input.Rest.IndexOf(endMark);
        if (length < 0)
        {
            text = "";
            return FailAtEnd(message);
        }

        text = _input.Read(length).ToString();
        _input.Skip(endMark.Length);
        return true;
    }

    private void CheckEnd()
    {
        if (_builder.OpenElementCount > 0)
        {
            FailAtEnd($"The element '{_builder.OpenTagName}' does not have an end tag.");
        }
        else if (_input.InvalidCharacter is not null)
        {
            FailAtEnd("");
        }
        else if (!_builder.IsFragment && !_builder.HasRootElement)
        {
            Fail("The document does not have any element.");
        }
    }

    private bool RequireWhiteSpace()
    {
        return _input.SkipWhiteSpace() || Fail("A space is missing.");
    }

    private bool Require(string text)
    {
        return _input.SkipText(text) || Fail($"The characters '{text}' are missing.");
    }

    // The result is always false, for use at the end of a method.
    private bool Fail(string message)
    {
        _outcome = XmlParseOutcome.Invalid;

        // An error that did not stop the reader is less important.
        Error = CreateError(message);
        return false;
    }

    // For something that is missing at the end. That can be the place of a character that is not
    // valid.
    private bool FailAtEnd(string message)
    {
        _input.SkipToEnd();
        var actualMessage = _input.InvalidCharacter is { } character
            ? $"The character U+{(int)character:X4} is not valid."
            : message;
        return Fail(actualMessage);
    }

    private XmlParseError CreateError(string message)
    {
        return new XmlParseError(message, _markup.TextBefore);
    }
}
