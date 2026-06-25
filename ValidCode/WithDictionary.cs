// ReSharper disable All
namespace ValidCode;

using System;
using System.Collections.Generic;

public sealed class WithDictionary : IDisposable
{
    private readonly Dictionary<string, Disposable> map = new();

    public void M(string key)
    {
        if (map.ContainsKey(key))
        {
            return;
        }

        var disposable = new Disposable();
        map.Add(key, disposable);
    }

    public void Dispose()
    {
        foreach (var disposable in map.Values)
        {
            disposable.Dispose();
        }

        map.Clear();
    }
}
