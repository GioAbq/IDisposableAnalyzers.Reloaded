namespace IDisposableAnalyzers;

using Gu.Roslyn.AnalyzerExtensions;

internal class IAsyncDisposableType : QualifiedType
{
    internal readonly QualifiedMethod DisposeAsync;

    internal IAsyncDisposableType()
        : base("System.IAsyncDisposable")
    {
        DisposeAsync = new QualifiedMethod(this, nameof(DisposeAsync));
    }
}
