namespace ValidCode;

using System;
using System.IO;

public sealed class ReassigningField : IDisposable
{
    private Stream? stream;

    public void DisposeAndReassign()
    {
#pragma warning disable CS8602 // Dereference of a possibly null reference.
        stream.Dispose();
#pragma warning restore CS8602 // Dereference of a possibly null reference.
        stream = File.OpenRead(string.Empty);
    }

    public void ConditionalDisposeAndReassign()
    {
        stream?.Dispose();
        stream = File.OpenRead(string.Empty);
    }

    public void Dispose()
    {
        stream?.Dispose();
    }
}
