// ReSharper disable All
namespace ValidCode;

using System;

public sealed class Lazy : IDisposable
{
    private readonly IDisposable? created;
    private bool disposed;
    private IDisposable? lazyDisposable;
    private IDisposable? compoundLazyDisposable;

    public Lazy(IDisposable? injected)
    {
        Disposable = injected ?? (created = new Disposable());
    }

    public IDisposable Disposable { get; }

    public IDisposable LazyDisposable => lazyDisposable ?? (lazyDisposable = new Disposable());
    
    public IDisposable CompoundLazyDisposable => compoundLazyDisposable ??= new Disposable();

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        created?.Dispose();
        lazyDisposable?.Dispose();
        compoundLazyDisposable?.Dispose();
    }
}
