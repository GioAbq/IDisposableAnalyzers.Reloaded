// ReSharper disable All
namespace IDisposableAnalyzers.Test.Sandbox;

using System.IO;

public sealed class C
{
    private static readonly Stream StaticStream = File.OpenRead(string.Empty);
    private Stream stream;

    public C(Stream stream)
    {
        this.stream = stream;
        this.stream = StaticStream;
        Stream = stream;
        Stream = StaticStream;
    }

    public Stream Stream
    {
        get { return stream; }
        private set { stream = value; }
    }
}
