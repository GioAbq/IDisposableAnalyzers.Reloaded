namespace IDisposableAnalyzers;

using Gu.Roslyn.AnalyzerExtensions;

internal class SingleAssignmentDisposableType : QualifiedType
{
    internal readonly QualifiedProperty Disposable;

    internal SingleAssignmentDisposableType()
        : base("System.Reactive.Disposables.SingleAssignmentDisposable")
    {
        Disposable = new QualifiedProperty(this, nameof(Disposable));
    }
}
