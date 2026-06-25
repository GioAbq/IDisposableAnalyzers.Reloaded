namespace ValidCode.Constructors;

using System;

public sealed class Two : IDisposable
{
    private readonly IDisposable disposable;
    private bool disposed;

    public Two(int _)
    {
        disposable = new Disposable();
    }

    public Two(string _)
    {
        disposable = new Disposable();
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        disposable?.Dispose();
    }
}
