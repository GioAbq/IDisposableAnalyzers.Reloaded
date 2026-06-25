namespace IDisposableAnalyzers;

using Gu.Roslyn.AnalyzerExtensions;

internal class CompositeDisposableType : QualifiedType
{
    internal readonly QualifiedMethod Add;

    internal CompositeDisposableType()
        : base("System.Reactive.Disposables.CompositeDisposable")
    {
        Add = new QualifiedMethod(this, nameof(Add));
    }
}
