using System;
using System.Threading;
using HyperText.Dom;
using HyperText.Dom.CustomElements;

namespace HyperText.Parsing;

/// <summary>
/// Creates a fragment from markup that arrives in several parts, for example because a program
/// converts a long text block by block. The result is the same as that of
/// <see cref="HtmlParser.ParseFragment" /> for all parts together.
/// </summary>
/// <remarks>
/// <para>
/// An element can start in one part and end in a later one. Each tag, comment and character
/// reference has to be complete within its part.
/// </para>
/// <para>Only one thread at a time can use an instance and its document.</para>
/// </remarks>
public sealed class HtmlFragmentParser
{
    private const int TokensPerCancellationCheck = 256;

    private readonly HtmlParserOptions _options;
    private readonly Element _contextElement;
    private readonly Action<Element, int>? _elementCreated;
    private readonly DocumentFragment _fragment;
    private HtmlTreeBuilder? _builder;
    private bool _isFinished;

    // How the text goes on after the last part. This is not ordinary markup inside an element such
    // as "title".
    private HtmlTokenizerState _state = HtmlTokenizerState.Data;

    private HtmlParseOutcome _outcome = HtmlParseOutcome.Complete;

    /// <summary>
    /// Whether all elements so far have ended, so that the next part does not depend on the
    /// previous ones. After one of the limits, the value is true as well, because further parts do
    /// not have an effect anymore.
    /// </summary>
    public bool IsComplete => _builder is not { } builder
        || _outcome is not HtmlParseOutcome.Complete
        || (builder.IsAtRoot && _state is HtmlTokenizerState.Data);

    /// <summary>Creates a parser for one fragment.</summary>
    /// <param name="options">The limits, which apply to all parts together.</param>
    /// <param name="contextElement">
    /// The element whose content the fragment will be. The meaning of the markup depends on it. For
    /// example, a table row is only possible in a table. The element itself does not change.
    /// </param>
    /// <param name="elementCreated">
    /// Called for each start tag with an element in the fragment, or null. The number is the place
    /// of the start tag in its part. The method must not change the tree.
    /// </param>
    public HtmlFragmentParser(HtmlParserOptions options, Element contextElement, Action<Element, int>? elementCreated = null)
    {
        _options = options;
        _contextElement = contextElement;
        _elementCreated = elementCreated;
        _fragment = contextElement.Document.CreateFragment();
        _fragment.BelongsToTemplate = contextElement is { Tag: HtmlTag.Template } or { BelongsToTemplate: true };
    }

    /// <summary>Adds the next part of the markup.</summary>
    /// <param name="markup">The markup.</param>
    /// <param name="cancellationToken">
    /// Stops the operation early. The fragment then has the nodes that were created so far.
    /// </param>
    /// <returns>
    /// Whether the fragment contains all parts so far. After any other result than
    /// <see cref="HtmlParseOutcome.Complete" />, further parts are left out.
    /// </returns>
    /// <exception cref="InvalidOperationException">The fragment is finished.</exception>
    public HtmlParseOutcome Parse(string markup, CancellationToken cancellationToken)
    {
        RequireUnfinished();
        if (_outcome is not HtmlParseOutcome.Complete)
        {
            return _outcome;
        }

        using var operation = ChangeOperation.Begin();
        var tokenizer = new HtmlTokenizer(markup, false);
        if (_builder is null)
        {
            _builder = new HtmlTreeBuilder(tokenizer, _options, _fragment, _contextElement, _contextElement.ChildRegistry);
        }
        else
        {
            _builder.Continue(tokenizer, _state);
        }

        _outcome = ReadTokens(tokenizer, _builder, cancellationToken);
        return _outcome;
    }

    /// <summary>Closes all elements that are still open.</summary>
    /// <returns>The nodes and the outcome.</returns>
    /// <exception cref="InvalidOperationException">The fragment is finished already.</exception>
    public HtmlFragmentParseResult Finish()
    {
        RequireUnfinished();
        _isFinished = true;
        if (_builder is null)
        {
            return new HtmlFragmentParseResult(_fragment, _outcome);
        }

        using var operation = ChangeOperation.Begin();
        _builder.Finish();
        if (!_builder.CopySelectedOptions(_options.MaximumNodeCount) && _outcome is HtmlParseOutcome.Complete)
        {
            _outcome = HtmlParseOutcome.NodeLimitReached;
        }

        _fragment.Document.UpgradeSubtree(_fragment);
        return new HtmlFragmentParseResult(_fragment, _outcome);
    }

    private void RequireUnfinished()
    {
        if (_isFinished)
        {
            throw new InvalidOperationException("The fragment is finished.");
        }
    }

    private HtmlParseOutcome ReadTokens(HtmlTokenizer tokenizer, HtmlTreeBuilder builder, CancellationToken cancellationToken)
    {
        var tokenCount = 0L;
        while (true)
        {
            if (tokenCount % TokensPerCancellationCheck == 0 && cancellationToken.IsCancellationRequested)
            {
                return HtmlParseOutcome.Canceled;
            }

            _state = tokenizer.State;
            var token = tokenizer.ReadToken();
            if (token.Kind is HtmlTokenKind.EndOfFile)
            {
                return HtmlParseOutcome.Complete;
            }

            var previousElement = builder.LastElement;
            builder.ProcessToken(token);
            if (token.Kind is HtmlTokenKind.StartTag && builder.LastElement is { } element && element != previousElement)
            {
                _elementCreated?.Invoke(element, tokenizer.TokenStart);
            }

            if (builder.NodeCount >= _options.MaximumNodeCount)
            {
                return HtmlParseOutcome.NodeLimitReached;
            }

            if (builder.OpenElementCount >= _options.MaximumOpenElementCount)
            {
                return HtmlParseOutcome.OpenElementLimitReached;
            }

            tokenCount++;
        }
    }
}
