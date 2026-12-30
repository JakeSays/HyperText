using System.Threading;

namespace HyperText.Fuzzer;

// Distributes the case numbers to the threads.
internal sealed class CaseQueue
{
    private readonly int _firstNumber;
    private readonly int _count;
    private int _startedCount;

    public CaseQueue(int firstNumber, int count)
    {
        _firstNumber = firstNumber;
        _count = count;
    }

    // The result is false at the end of the queue.
    public bool GetNext(out int number)
    {
        var index = Interlocked.Increment(ref _startedCount) - 1;
        number = _firstNumber + index;
        return index < _count;
    }
}
