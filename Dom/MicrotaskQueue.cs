using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using HyperText.Dom.Elements;

namespace HyperText.Dom;

/// <summary>
/// Work that waits until the current operation is complete, such as the reports of mutation
/// observers. The control runs this queue after each operation. Code that uses a document alone
/// calls <see cref="Run" /> itself.
/// </summary>
public sealed class MicrotaskQueue
{
    private readonly Queue<Action> _tasks = new();

    // What the next report concerns: mutation observers with changes, and slots that display other
    // nodes.
    private readonly List<MutationObserver> _observers = [];
    private readonly OrderedDictionary<SlotElement, bool> _slots = [];
    private bool _isReportQueued;
    private bool _isRunning;

    /// <summary>
    /// Gets the exceptions of tasks and event listeners, which do not stop the others. If this is
    /// null, the first exception goes to the caller at the end.
    /// </summary>
    public Action<Exception>? ErrorHandler { get; set; }

    /// <summary>Whether nothing is waiting.</summary>
    public bool IsEmpty => _tasks.Count == 0;

    /// <summary>Adds a task to the end of the queue.</summary>
    /// <param name="task">The task.</param>
    public void Enqueue(Action task)
    {
        _tasks.Enqueue(task);
    }

    /// <summary>
    /// Runs all tasks, including those that are added on the way. A call from inside a task does
    /// nothing.
    /// </summary>
    public void Run()
    {
        if (_isRunning)
        {
            return;
        }

        _isRunning = true;
        var errors = new ErrorCollector(ErrorHandler);
        try
        {
            while (_tasks.TryDequeue(out var task))
            {
                errors.Run(task);
            }
        }
        finally
        {
            _isRunning = false;
        }

        errors.ThrowFirst();
    }

    // For an exception of the host's code that must not stop the current operation.
    internal void ReportError(Exception exception)
    {
        if (ErrorHandler is not null)
        {
            ErrorHandler(exception);
            return;
        }

        // The caller of "Run" gets it.
        var error = ExceptionDispatchInfo.Capture(exception);
        Enqueue(error.Throw);
    }

    // The caller adds each observer only once per report.
    internal void EnqueueObserver(MutationObserver observer)
    {
        _observers.Add(observer);
        EnqueueReport();
    }

    // A slot that changes several times reports this only once.
    internal void EnqueueSlot(SlotElement slot)
    {
        _slots.TryAdd(slot, true);
        EnqueueReport();
    }

    private void EnqueueReport()
    {
        if (!_isReportQueued)
        {
            _isReportQueued = true;
            Enqueue(Report);
        }
    }

    // One task serves all observers and slots. For observers, the order of their creation counts,
    // and not the order of the changes. The slots come last.
    private void Report()
    {
        _isReportQueued = false;
        var observers = _observers.ToArray();
        _observers.Clear();
        SlotElement[] slots = [.. _slots.Keys];
        _slots.Clear();
        Array.Sort(observers, (first, second) => first.CreationNumber.CompareTo(second.CreationNumber));
        var errors = new ErrorCollector(ErrorHandler);
        foreach (var observer in observers)
        {
            errors.Run(observer.Report);
        }

        foreach (var slot in slots)
        {
            errors.Run(slot.ReportChange);
        }

        errors.ThrowFirst();
    }
}
