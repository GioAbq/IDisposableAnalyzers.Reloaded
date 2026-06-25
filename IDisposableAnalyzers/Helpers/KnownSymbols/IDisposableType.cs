namespace IDisposableAnalyzers;

using Gu.Roslyn.AnalyzerExtensions;

internal class IDisposableType : QualifiedType
{
    internal readonly QualifiedMethod Dispose;

    internal IDisposableType()
        : base("System.IDisposable")
    {
        Dispose = new QualifiedMethod(this, nameof(Dispose));
    }
}
