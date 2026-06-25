// ReSharper disable All
namespace ValidCode.LeaveOpen;

using System;
using System.IO;
using System.Text;

public sealed class LeaveOpenFields : IDisposable
{
    private readonly FileStream stream;
    private readonly StreamReader reader;

    public LeaveOpenFields(string fileName)
    {
        stream = File.OpenRead(fileName);
        reader = new StreamReader(stream, new UTF8Encoding(), true, 1024, leaveOpen: true);
    }

    public string? ReadLine() => reader.ReadLine();

    public int ReadByte() => stream.ReadByte();

    public void Dispose()
    {
        stream.Dispose();
        reader.Dispose();
    }
}
