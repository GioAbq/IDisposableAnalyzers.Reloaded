// ReSharper disable All
namespace ValidCode.Collections;

using System.Collections;
using System.Collections.Generic;

internal class CustomCollection<T> : IList<T>
{
    private readonly List<T> inner = new();

    public int Count => inner.Count;

    public bool IsReadOnly => ((IList<T>)inner).IsReadOnly;

    public T this[int index]
    {
        get => inner[index];
        set => inner[index] = value;
    }

    public void Add(T item) => inner.Add(item);

    public void Clear() => inner.Clear();

    public bool Contains(T item) => inner.Contains(item);

    public void CopyTo(T[] array, int arrayIndex) => inner.CopyTo(array, arrayIndex);

    public bool Remove(T item) => inner.Remove(item);

    public int IndexOf(T item)
    {
        return inner.IndexOf(item);
    }

    public void Insert(int index, T item)
    {
        inner.Insert(index, item);
    }

    public void RemoveAt(int index)
    {
        inner.RemoveAt(index);
    }

    public IEnumerator<T> GetEnumerator()
    {
        return inner.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
