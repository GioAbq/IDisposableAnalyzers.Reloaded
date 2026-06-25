namespace IDisposableAnalyzers;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;

[DebuggerTypeProxy(typeof(SmallSetDebugView<>))]
[DebuggerDisplay("Count = {this.Count}")]
internal class SmallSet<T> : IReadOnlyList<T>
{
    private readonly List<T> inner = new();

    public int Count => inner.Count;

    public T this[int index] => inner[index];

    public IEnumerator<T> GetEnumerator() => inner.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable)inner).GetEnumerator();

    internal void RemoveAll(Predicate<T> match) => inner.RemoveAll(match);

    internal void Clear() => inner.Clear();

    internal bool Add(T item)
    {
        if (!inner.Contains(item))
        {
            inner.Add(item);
            return true;
        }

        return false;
    }
}
