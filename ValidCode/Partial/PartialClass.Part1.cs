namespace ValidCode.Partial;

using System;
using System.IO;

public partial class PartialClass : IDisposable
{
    private readonly IDisposable disposable = File.OpenRead(string.Empty);

    private bool disposed;

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void ThrowIfDisposed()
    {
        if (disposed)
        {
            throw new ObjectDisposedException(GetType().FullName);
        }
    }
}
