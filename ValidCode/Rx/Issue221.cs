// ReSharper disable All
namespace ValidCode;

using System;
using System.Reactive.Linq;

sealed class Issue221 : IDisposable
{
    private readonly IDisposable? subscription;
    private bool disposed;

    public Issue221(IObservable<object>? observable = null)
    {
        subscription = observable?.Subscribe(_ => { });
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        subscription?.Dispose();
    }

    private void ThrowIfDisposed()
    {
        if (disposed)
        {
            throw new ObjectDisposedException(GetType().FullName);
        }
    }
}
