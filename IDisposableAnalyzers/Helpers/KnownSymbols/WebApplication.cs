namespace IDisposableAnalyzers;

using Gu.Roslyn.AnalyzerExtensions;

internal class WebApplication : QualifiedType
{
    internal readonly QualifiedMethod Run;
    internal readonly QualifiedMethod RunAsync;

    internal WebApplication()
        : base("Microsoft.AspNetCore.Builder.WebApplication")
    {
        Run = new QualifiedMethod(this,      nameof(Run));
        RunAsync = new QualifiedMethod(this, nameof(RunAsync));
    }
}
