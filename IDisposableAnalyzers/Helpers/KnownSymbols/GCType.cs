namespace IDisposableAnalyzers;

using Gu.Roslyn.AnalyzerExtensions;

internal class GCType : QualifiedType
{
    internal readonly QualifiedMethod SuppressFinalize;

    internal GCType()
        : base("System.GC")
    {
        SuppressFinalize = new QualifiedMethod(this, nameof(SuppressFinalize));
    }
}
