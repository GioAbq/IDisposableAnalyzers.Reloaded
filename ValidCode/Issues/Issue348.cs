namespace ValidCode;

using System;
using System.Collections.Generic;
using System.Linq;

public sealed class Issue348 : IDisposable
{
    private bool disposed;

    public List<IDisposable> Disposables1 { get; } = new();

    public List<Disposable> Disposables2 { get; } = new();

    public void M()
    {
        foreach (var disposable in Disposables1)
        {
            disposable.Dispose();
        }

        Disposables1.Clear();

        if (Disposables2.Count > 0)
        {
            foreach (var disposable in Disposables2)
            {
                Disposables1.AddRange(new []{disposable}.Select(x => new Wrapper(disposable)));
            }
        }
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        foreach (var disposable in Disposables1)
        {
            disposable.Dispose();
        }

        Disposables1.Clear();
    }

    private sealed class Wrapper : IDisposable
    {
        private readonly Disposable disposable;

        public Wrapper(Disposable disposable)
        {
            this.disposable = disposable;
        }

        public void Dispose()
        {
        }
    }
}


