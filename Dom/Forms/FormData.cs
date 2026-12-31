using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Dom.Elements;

namespace HyperText.Dom.Forms;

/// <summary>The names and values that a form submits. A name can occur several times.</summary>
public sealed class FormData : IEnumerable<FormDataEntry>
{
    private readonly List<FormDataEntry> _entries = [];

    /// <summary>The number of entries.</summary>
    public int Count => _entries.Count;

    /// <summary>Creates an empty list of entries.</summary>
    public FormData()
    {
    }

    /// <summary>Collects the entries of a form, as its submission does it.</summary>
    /// <param name="form">The form.</param>
    /// <param name="submitter">
    /// The button that submits the form, or null. Other buttons do not have an entry.
    /// </param>
    /// <exception cref="DomException">
    /// The button does not belong to the form, or a listener of the event <c>formdata</c> calls
    /// this for its own form.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// The element is not a button that submits a form.
    /// </exception>
    public FormData(FormElement form, HtmlElement? submitter = null)
    {
        if (submitter is not null)
        {
            form.RequireSubmitter(submitter);
        }

        var data = form.CollectData(submitter, null)
            ?? throw new DomException(DomErrorKind.InvalidState, "The entries of this form are being collected already.");
        _entries.AddRange(data._entries);
    }

    /// <summary>Adds an entry with a text at the end.</summary>
    /// <param name="name">The name.</param>
    /// <param name="value">The text.</param>
    public void Append(string name, string value)
    {
        _entries.Add(new FormDataEntry(name, value));
    }

    /// <summary>Adds an entry with a file at the end.</summary>
    /// <param name="name">The name.</param>
    /// <param name="file">The file.</param>
    /// <param name="fileName">Another name for the file, or null.</param>
    public void Append(string name, HostFile file, string? fileName = null)
    {
        _entries.Add(new FormDataEntry(name, file, fileName));
    }

    /// <summary>Removes all entries with a name.</summary>
    /// <param name="name">The name.</param>
    public void Delete(string name)
    {
        _entries.RemoveAll(entry => entry.Name == name);
    }

    /// <summary>Finds the first entry with a name.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The entry, or null if the name does not occur.</returns>
    public FormDataEntry? FindEntry(string name)
    {
        return _entries.Find(entry => entry.Name == name);
    }

    /// <summary>Finds all entries with a name.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The entries in their order.</returns>
    public ImmutableArray<FormDataEntry> FindEntries(string name)
    {
        return [.. _entries.FindAll(entry => entry.Name == name)];
    }

    /// <summary>Checks whether a name occurs.</summary>
    /// <param name="name">The name.</param>
    /// <returns>True if there is at least one entry with the name.</returns>
    public bool Has(string name)
    {
        return FindEntry(name) is not null;
    }

    /// <summary>Replaces all entries with a name by one with a text.</summary>
    /// <param name="name">The name.</param>
    /// <param name="value">The text.</param>
    public void Set(string name, string value)
    {
        Set(new FormDataEntry(name, value));
    }

    /// <summary>Replaces all entries with a name by one with a file.</summary>
    /// <param name="name">The name.</param>
    /// <param name="file">The file.</param>
    /// <param name="fileName">Another name for the file, or null.</param>
    public void Set(string name, HostFile file, string? fileName = null)
    {
        Set(new FormDataEntry(name, file, fileName));
    }

    internal FormData Clone()
    {
        var copy = new FormData();
        copy.AddRange(this);
        return copy;
    }

    internal void AddRange(FormData other)
    {
        _entries.AddRange(other._entries);
    }

    /// <summary>Lists the entries in their order.</summary>
    /// <returns>An enumerator.</returns>
    public IEnumerator<FormDataEntry> GetEnumerator()
    {
        return _entries.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    // The new entry has the place of the first old one.
    private void Set(FormDataEntry entry)
    {
        var index = _entries.FindIndex(other => other.Name == entry.Name);
        if (index < 0)
        {
            _entries.Add(entry);
            return;
        }

        Delete(entry.Name);
        _entries.Insert(index, entry);
    }
}
