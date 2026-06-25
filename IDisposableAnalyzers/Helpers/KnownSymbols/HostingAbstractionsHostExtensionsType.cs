namespace IDisposableAnalyzers;

using Gu.Roslyn.AnalyzerExtensions;

internal class HostingAbstractionsHostExtensionsType : QualifiedType
{
    internal readonly QualifiedMethod Run;
    internal readonly QualifiedMethod RunAsync;

    internal HostingAbstractionsHostExtensionsType()
        : base("Microsoft.Extensions.Hosting.HostingAbstractionsHostExtensions")
    {
        Run = new QualifiedMethod(this, nameof(Run));
        RunAsync = new QualifiedMethod(this, nameof(RunAsync));
    }
}
