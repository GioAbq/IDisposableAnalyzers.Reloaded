namespace ValidCode.StructBuilder;

using System;
using System.Buffers;
using System.Buffers.Binary;
using System.Buffers.Text;
using System.Diagnostics;
using System.Threading;

[DebuggerDisplay("{ToString(),nq}")]
public struct Request : IDisposable
{
    private static int id;

    private readonly byte[] bytes = ArrayPool<byte>.Shared.Rent(1024);
    private int position = 4;

    public Request()
    {
    }

    public void Dispose() => ArrayPool<byte>.Shared.Return(bytes);

    internal static int GetNextValidId() => Interlocked.Increment(ref id);

#pragma warning disable IDE0060 // Remove unused parameter
    internal Request Append(string? value, string? name = null)
#pragma warning restore IDE0060 // Remove unused parameter
    {
        if (value is not null)
        {
            foreach (var c in value)
            {
                bytes[position] = (byte)c;
                position++;
            }
        }

        bytes[position] = 0;
        position++;
        return this;
    }

    internal Request Append(int value, string? name = null)
    {
        if (Utf8Formatter.TryFormat(value, bytes.AsSpan(position), out var bytesWritten))
        {
            position += bytesWritten;
            bytes[position] = 0;
            position++;
            return this;
        }

        throw new InvalidOperationException($"error writing {name}");
    }

    internal Request Append(bool value, string? name = null) => Append(value ? 1 : 0, name);

    internal ReadOnlyMemory<byte> LengthPrefixed()
    {
        BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(0), position - 4);
        return new(bytes, 0, position);
    }
}
