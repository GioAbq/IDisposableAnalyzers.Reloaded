namespace IDisposableAnalyzers;

using Gu.Roslyn.AnalyzerExtensions;

internal class ResourceManagerType : QualifiedType
{
    internal readonly QualifiedMethod GetStream;
    internal readonly QualifiedMethod GetResourceSet;

    internal ResourceManagerType()
        : base("System.Resources.ResourceManager")
    {
        GetStream = new QualifiedMethod(this, nameof(GetStream));
        GetResourceSet = new QualifiedMethod(this, nameof(GetResourceSet));
    }
}
