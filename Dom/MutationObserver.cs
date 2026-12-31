using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;

namespace HyperText.Dom;

/// <summary>
/// Collects changes below chosen nodes, and reports them together from the
/// <see cref="MicrotaskQueue" /> of the document. The callback can change the tree.
/// </summary>
public sealed class MutationObserver
{
    private static long _lastCreationNumber;

    private readonly Action<ImmutableArray<MutationRecord>, MutationObserver> _callback;
    private readonly WeakList<Node> _nodes = new();

    // Observers of removed nodes that end with the next report.
    private readonly List<Node> _nodesWithTransientObservers = [];

    private readonly ImmutableArray<MutationRecord>.Builder _records = ImmutableArray.CreateBuilder<MutationRecord>();
    private bool _isQueued;

    // Older observers have smaller numbers. Threads that parse different messages can create
    // observers at the same time.
    internal long CreationNumber { get; } = Interlocked.Increment(ref _lastCreationNumber);

    /// <summary>
    /// Creates an observer. It learns about nothing until <see cref="Observe" /> is called.
    /// </summary>
    /// <param name="callback">
    /// What to call with the records of all changes since the last call.
    /// </param>
    public MutationObserver(Action<ImmutableArray<MutationRecord>, MutationObserver> callback)
    {
        _callback = callback;
    }

    /// <summary>
    /// Starts to observe a node. If the node is observed already, the options replace the former
    /// ones.
    /// </summary>
    /// <param name="target">The node.</param>
    /// <param name="options">Which changes to observe.</param>
    public void Observe(Node target, MutationObserverOptions options)
    {
        target.Document.HasMutationObservers = true;
        if (RegisteredObserver.Register(target, this, options))
        {
            _nodes.Add(target);
        }
    }

    /// <summary>Stops to observe all nodes. Changes that were not reported yet are lost.</summary>
    public void Disconnect()
    {
        foreach (var node in _nodes.GetItems())
        {
            RegisteredObserver.Unregister(node, this);
            _nodes.Remove(node);
        }

        EndTransientObservers();
        _records.Clear();
    }

    /// <summary>
    /// Returns the changes that were not reported yet. The callback does not get them anymore.
    /// </summary>
    /// <returns>The records in the order of the changes.</returns>
    public ImmutableArray<MutationRecord> TakeRecords()
    {
        var records = _records.ToImmutable();
        _records.Clear();
        return records;
    }

    internal void AddRecord(MutationRecord record)
    {
        _records.Add(record);
        EnqueueReport(record.Target.Document);
    }

    // The report also ends the observation of this node, so one is necessary even if it is empty.
    internal void AddTransientNode(Node node)
    {
        _nodesWithTransientObservers.Add(node);
        EnqueueReport(node.Document);
    }

    internal void Report()
    {
        _isQueued = false;
        EndTransientObservers();
        var records = TakeRecords();
        if (!records.IsEmpty)
        {
            _callback(records, this);
        }
    }

    private void EnqueueReport(Document document)
    {
        if (!_isQueued)
        {
            _isQueued = true;
            document.Microtasks.EnqueueObserver(this);
        }
    }

    private void EndTransientObservers()
    {
        foreach (var node in _nodesWithTransientObservers)
        {
            RegisteredObserver.UnregisterTransient(node, this);
        }

        _nodesWithTransientObservers.Clear();
    }
}
