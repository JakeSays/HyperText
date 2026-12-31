using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Dom;

namespace HyperText.Style.Selectors;

/// <summary>
/// Finds elements with the selectors of CSS, such as <c>table > tr:first-child</c>.
/// </summary>
public static class SelectorExtensions
{
    extension(Element element)
    {
        /// <summary>Checks whether any of the selectors matches the element.</summary>
        /// <param name="selectors">The selectors, separated by commas.</param>
        /// <returns>Whether the element matches.</returns>
        /// <exception cref="DomException">A selector is not valid.</exception>
        public bool Matches(string selectors)
        {
            var query = new SelectorQuery(selectors, element);
            return query.Matches(element);
        }

        /// <summary>
        /// Finds the closest element that matches: the element itself or one of its ancestors.
        /// </summary>
        /// <param name="selectors">The selectors, separated by commas.</param>
        /// <returns>The element, or null if none of them matches.</returns>
        /// <exception cref="DomException">A selector is not valid.</exception>
        public Element? FindClosest(string selectors)
        {
            var query = new SelectorQuery(selectors, element);
            for (var candidate = element; candidate is not null; candidate = candidate.ParentElement)
            {
                if (query.Matches(candidate))
                {
                    return candidate;
                }
            }

            return null;
        }
    }

    extension(ContainerNode container)
    {
        /// <summary>Finds the first descendant that matches any of the selectors.</summary>
        /// <param name="selectors">The selectors, separated by commas.</param>
        /// <returns>The element, or null if none of them matches.</returns>
        /// <exception cref="DomException">A selector is not valid.</exception>
        public Element? QuerySelector(string selectors)
        {
            foreach (var element in FindMatches(container, selectors))
            {
                return element;
            }

            return null;
        }

        /// <summary>Finds all descendants that match any of the selectors.</summary>
        /// <param name="selectors">The selectors, separated by commas.</param>
        /// <returns>
        /// The elements in the order of the document. Later changes of the document do not affect
        /// the result.
        /// </returns>
        /// <exception cref="DomException">A selector is not valid.</exception>
        public ImmutableArray<Element> QuerySelectorAll(string selectors)
        {
            return [.. FindMatches(container, selectors)];
        }
    }

    private static IEnumerable<Element> FindMatches(ContainerNode container, string selectors)
    {
        var query = new SelectorQuery(selectors, container);
        foreach (var node in container.Descendants)
        {
            if (node is Element element && query.Matches(element))
            {
                yield return element;
            }
        }
    }
}
