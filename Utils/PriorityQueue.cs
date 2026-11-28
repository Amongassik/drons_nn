using System;
using System.Collections.Generic;

public class PriorityQueue<TElement, TPriority> where TPriority : IComparable<TPriority>
{
    private readonly List<(TElement Element, TPriority Priority)> _heap = new List<(TElement, TPriority)>();

    public int Count => _heap.Count;

    public void Clear() => _heap.Clear();

    public void Enqueue(TElement element, TPriority priority)
    {
        _heap.Add((element, priority));
        int i = _heap.Count - 1;
        
        while (i > 0)
        {
            int parent = (i - 1) / 2;
            if (_heap[parent].Priority.CompareTo(_heap[i].Priority) <= 0) break;
            
            var temp = _heap[parent];
            _heap[parent] = _heap[i];
            _heap[i] = temp;
            i = parent;
        }
    }

    public TElement Dequeue()
    {
        if (_heap.Count == 0) throw new InvalidOperationException("Queue is empty.");
        
        var result = _heap[0].Element;
        int lastIndex = _heap.Count - 1;
        _heap[0] = _heap[lastIndex];
        _heap.RemoveAt(lastIndex);
        
        int i = 0;
        while (true)
        {
            int left = 2 * i + 1;
            int right = 2 * i + 2;
            int smallest = i;

            if (left < _heap.Count && _heap[left].Priority.CompareTo(_heap[smallest].Priority) < 0)
                smallest = left;
            if (right < _heap.Count && _heap[right].Priority.CompareTo(_heap[smallest].Priority) < 0)
                smallest = right;

            if (smallest == i) break;

            var temp = _heap[i];
            _heap[i] = _heap[smallest];
            _heap[smallest] = temp;
            i = smallest;
        }
        return result;
    }

    public TElement Peek()
    {
        if (_heap.Count == 0) throw new InvalidOperationException("Queue is empty.");
        return _heap[0].Element;
    }

    public bool TryPeek(out TElement element)
    {
        if (_heap.Count == 0)
        {
            element = default;
            return false;
        }
        element = _heap[0].Element;
        return true;
    }
}