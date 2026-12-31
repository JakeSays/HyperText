using System.Collections;
using System.Collections.Generic;
using HyperText.Dom.Elements;

namespace HyperText.Dom.CustomElements;

/// <summary>
/// The states of a custom element, such as <c>checked</c>. A style sheet can use them with
/// <c>:state(checked)</c>.
/// </summary>
public sealed class CustomStateSet : IEnumerable<string>
{
    private readonly HtmlElement _element;

    // The order of the additions stays.
    private readonly List<string> _states = [];

    /// <summary>The number of states.</summary>
    public int Count => _states.Count;

    internal CustomStateSet(HtmlElement element)
    {
        _element = element;
    }

    /// <summary>Adds a state.</summary>
    /// <param name="state">The name.</param>
    /// <returns>False if the state was there already.</returns>
    public bool Add(string state)
    {
        if (_states.Contains(state))
        {
            return false;
        }

        _states.Add(state);
        _element.Document.CompleteStateChange(_element);
        return true;
    }

    /// <summary>Removes a state.</summary>
    /// <param name="state">The name.</param>
    /// <returns>False if the state was not there.</returns>
    public bool Remove(string state)
    {
        if (!_states.Remove(state))
        {
            return false;
        }

        _element.Document.CompleteStateChange(_element);
        return true;
    }

    /// <summary>Removes all states.</summary>
    public void Clear()
    {
        if (_states.Count > 0)
        {
            _states.Clear();
            _element.Document.CompleteStateChange(_element);
        }
    }

    /// <summary>Checks whether the element has a state.</summary>
    /// <param name="state">The name.</param>
    /// <returns>True if the state is there.</returns>
    public bool Contains(string state)
    {
        return _states.Contains(state);
    }

    /// <summary>Lists the states in the order of their addition.</summary>
    /// <returns>An enumerator.</returns>
    public IEnumerator<string> GetEnumerator()
    {
        return _states.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
