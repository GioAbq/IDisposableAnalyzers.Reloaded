namespace IDisposableAnalyzers;

using Gu.Roslyn.AnalyzerExtensions;

internal class SerialDisposableType : QualifiedType
{
    internal readonly QualifiedProperty Disposable;

    internal SerialDisposableType()
        : base("System.Reactive.Disposables.SerialDisposable")
    {
        Disposable = new QualifiedProperty(this, nameof(Disposable));
    }
}
