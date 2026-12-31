using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace HyperText.Dom;

/// <summary>
/// A live view of an attribute that contains words, such as <c>class</c>. Each word occurs once.
/// </summary>
public sealed class TokenList : IEnumerable<string>
{
    private readonly Element _element;
    private readonly AttributeName _attribute;
    private readonly ImmutableArray<string> _supportedTokens;
    private string? _source;
    private ImmutableArray<string> _tokens = [];

    /// <summary>The number of different words.</summary>
    public int Count => Tokens.Length;

    /// <summary>The value of the attribute, or an empty string if it is missing.</summary>
    public string Value
    {
        get => _element.GetAttribute(_attribute) ?? "";
        set => _element.SetAttribute(_attribute, value);
    }

    /// <summary>Returns a word by its position.</summary>
    /// <param name="index">The position, starting at 0.</param>
    /// <returns>The word, or null if the position is outside of the list.</returns>
    public string? this[int index] => index >= 0 && index < Count
        ? Tokens[index]
        : null;

    private ImmutableArray<string> Tokens
    {
        get
        {
            var source = _element.GetAttribute(_attribute);
            if (!ReferenceEquals(source, _source))
            {
                _source = source;
                _tokens = Parse(source);
            }

            return _tokens;
        }
    }

    // The default value of the supported words stands for an attribute that allows any word.
    internal TokenList(Element element, AttributeName attribute, ImmutableArray<string> supportedTokens = default)
    {
        _element = element;
        _attribute = attribute;
        _supportedTokens = supportedTokens;
    }

    /// <summary>Checks whether a word is in the list.</summary>
    /// <param name="token">The word. Upper and lower case are different.</param>
    /// <returns>True if the word is there.</returns>
    public bool Contains(string token)
    {
        return Tokens.Contains(token);
    }

    /// <summary>Adds words that are not in the list yet.</summary>
    /// <param name="tokens">The words.</param>
    /// <exception cref="DomException">
    /// One of the words is empty or contains white space.
    /// </exception>
    public void Add(params ReadOnlySpan<string> tokens)
    {
        RequireValid(tokens);
        var changed = Tokens;
        foreach (var token in tokens)
        {
            changed = changed.Contains(token)
                ? changed
                : changed.Add(token);
        }

        Change(changed);
    }

    /// <summary>Removes words.</summary>
    /// <param name="tokens">The words.</param>
    /// <exception cref="DomException">
    /// One of the words is empty or contains white space.
    /// </exception>
    public void Remove(params ReadOnlySpan<string> tokens)
    {
        RequireValid(tokens);
        var changed = Tokens;
        foreach (var token in tokens)
        {
            changed = changed.Remove(token);
        }

        Change(changed);
    }

    /// <summary>Adds a word, or removes it if it is there.</summary>
    /// <param name="token">The word.</param>
    /// <param name="isPresent">
    /// Whether the word is there at the end, or null for the opposite of now.
    /// </param>
    /// <returns>True if the word is there now.</returns>
    /// <exception cref="DomException">The word is empty or contains white space.</exception>
    public bool Toggle(string token, bool? isPresent = null)
    {
        RequireValid(token);
        var isThere = Contains(token);
        var isNeeded = isPresent ?? !isThere;
        if (isNeeded && !isThere)
        {
            Change(Tokens.Add(token));
        }

        if (!isNeeded && isThere)
        {
            Change(Tokens.Remove(token));
        }

        return isNeeded;
    }

    /// <summary>Puts a word in place of another one.</summary>
    /// <param name="token">The word to replace.</param>
    /// <param name="newToken">The new word.</param>
    /// <returns>False if the first word is not in the list. Nothing changes then.</returns>
    /// <exception cref="DomException">
    /// One of the words is empty or contains white space.
    /// </exception>
    public bool Replace(string token, string newToken)
    {
        // The standard checks both words for the first error before it looks for the second one.
        RequireNotEmpty(token);
        RequireNotEmpty(newToken);
        RequireValid(token, newToken);
        var index = Tokens.IndexOf(token);
        if (index < 0)
        {
            return false;
        }

        // If the new word is in the list already, the earlier one of the two places stays.
        var newIndex = Tokens.IndexOf(newToken);
        var changed = Tokens.SetItem(index, newToken);
        if (newIndex >= 0 && newIndex != index)
        {
            changed = changed.RemoveAt(Math.Max(index, newIndex));
            changed = changed.SetItem(Math.Min(index, newIndex), newToken);
        }

        Change(changed);
        return true;
    }

    /// <summary>Checks whether a word has a meaning in this attribute.</summary>
    /// <param name="token">The word. Upper and lower case are equal here.</param>
    /// <returns>True if the HTML Standard defines the word.</returns>
    /// <exception cref="NotSupportedException">
    /// The attribute allows any word, as <c>class</c> does.
    /// </exception>
    public bool Supports(string token)
    {
        if (_supportedTokens.IsDefault)
        {
            throw new NotSupportedException("The attribute does not have a list of supported words.");
        }

        return _supportedTokens.Contains(AsciiLetters.ToLower(token));
    }

    /// <summary>Lists the words as they are at this moment.</summary>
    /// <returns>An enumerator.</returns>
    public IEnumerator<string> GetEnumerator()
    {
        return ((IEnumerable<string>)Tokens).GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    /// <summary>Returns the value of the attribute.</summary>
    /// <returns>The same as <see cref="Value" />.</returns>
    public override string ToString()
    {
        return Value;
    }

    internal static ImmutableArray<string> Parse(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return [];
        }

        var tokens = ImmutableArray.CreateBuilder<string>();
        var knownTokens = new HashSet<string>();
        foreach (var range in text.AsSpan().SplitAny(AsciiWhiteSpace.Characters))
        {
            var token = text[range];
            if (token is not "" && knownTokens.Add(token))
            {
                tokens.Add(token);
            }
        }

        return tokens.DrainToImmutable();
    }

    private static void RequireValid(params ReadOnlySpan<string> tokens)
    {
        foreach (var token in tokens)
        {
            RequireNotEmpty(token);
            if (token.AsSpan().ContainsAny(AsciiWhiteSpace.Characters))
            {
                throw new DomException(DomErrorKind.InvalidCharacter, $"The word '{token}' contains white space.");
            }
        }
    }

    private static void RequireNotEmpty(string token)
    {
        if (token is "")
        {
            throw new DomException(DomErrorKind.Syntax, "A word must not be empty.");
        }
    }

    // As in the standard, the attribute gets its new value even if the words are the same as
    // before.
    private void Change(ImmutableArray<string> tokens)
    {
        if (!tokens.IsEmpty || _element.HasAttribute(_attribute))
        {
            _element.SetAttribute(_attribute, string.Join(' ', tokens));
        }
    }
}
