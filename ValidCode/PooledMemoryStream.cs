namespace ValidCode;

using System;
using System.Collections.Concurrent;
using System.IO;

internal class PooledMemoryStream : Stream
{
    private static readonly ConcurrentQueue<MemoryStream> Pool = new();
    private readonly MemoryStream inner;

    private bool disposed;

    private PooledMemoryStream(MemoryStream inner)
    {
        this.inner = inner;
    }

    /// <inheritdoc/>
    public override bool CanRead => !disposed;

    /// <inheritdoc/>
    public override bool CanSeek => !disposed;

    /// <inheritdoc/>
    public override bool CanWrite => !disposed;

    /// <see cref="MemoryStream.Length"/>
    public override long Length => inner.Length;

    /// <inheritdoc/>
    public override long Position
    {
        get => inner.Position;
        set => inner.Position = value;
    }

    /// <inheritdoc/>
    public override void Flush()
    {
        // nop
    }

    /// <inheritdoc/>
    public override long Seek(long offset, SeekOrigin origin) => inner.Seek(offset, origin);

    /// <inheritdoc/>
    public override void SetLength(long value) => inner.SetLength(value);

    /// <inheritdoc/>
    public override int Read(byte[] buffer, int offset, int count)
    {
        CheckDisposed();
        return inner.Read(buffer, offset, count);
    }

    /// <inheritdoc/>
    public override void Write(byte[] buffer, int offset, int count)
    {
        CheckDisposed();
        inner.Write(buffer, offset, count);
    }

    internal static PooledMemoryStream Borrow()
    {
        if (Pool.TryDequeue(out var stream))
        {
            return new PooledMemoryStream(stream);
        }

        return new PooledMemoryStream(new MemoryStream());
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        if (disposing)
        {
            inner.SetLength(0);
            Pool.Enqueue(inner);
        }

        base.Dispose(disposing);
    }

    private void CheckDisposed()
    {
        if (disposed)
        {
            throw new ObjectDisposedException(GetType().FullName);
        }
    }
}
