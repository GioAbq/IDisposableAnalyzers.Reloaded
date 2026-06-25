namespace IDisposableAnalyzers;

using Gu.Roslyn.AnalyzerExtensions;

internal class RxDisposableType : QualifiedType
{
    internal readonly QualifiedMethod Create;
    internal readonly QualifiedProperty Empty;

    internal RxDisposableType()
        : base("System.Reactive.Disposables.Disposable")
    {
        Create = new QualifiedMethod(this, nameof(Create));
        Empty = new QualifiedProperty(this, nameof(Empty));
    }
}
