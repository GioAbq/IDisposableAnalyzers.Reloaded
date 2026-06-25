namespace ValidCode;

using System.Collections.Generic;
using System.IO;

public class Issue150
{
    public Issue150(string name)
    {
        Name = name;
        if (File.Exists(name))
        {
            AllText = File.ReadAllText(name);
            AllLines = File.ReadAllLines(name);
        }
    }

    public string Name { get; }

    public bool Exists => File.Exists(Name);

    public string? AllText { get; }

    public IReadOnlyList<string>? AllLines { get; }
}
