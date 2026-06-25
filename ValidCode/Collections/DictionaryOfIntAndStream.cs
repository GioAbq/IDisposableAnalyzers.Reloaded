// ReSharper disable All
namespace ValidCode.Collections;

using System.Collections.Generic;
using System.IO;

public class DictionaryOfIntAndStream
{
    private readonly Dictionary<int, Stream> streams = new();

    public DictionaryOfIntAndStream()
    {
        streams[0] = File.OpenRead(string.Empty);
    }

    public Stream Get(int i)
    {
        return streams[i];
    }

    public void Set(int i, string fileName)
    {
        if (streams.TryGetValue(i, out var stream))
        {
            stream.Dispose();
        }

        streams[i] = File.OpenRead(fileName);
    }
}
