namespace IDisposableAnalyzers;

using Gu.Roslyn.AnalyzerExtensions;

// ReSharper disable once InconsistentNaming
internal class IListType : QualifiedType
{
    internal readonly QualifiedMethod Add;
    internal readonly QualifiedMethod Remove;

    internal IListType()
        : base("System.Collections.IList")
    {
        Add = new QualifiedMethod(this, nameof(Add));
        Remove = new QualifiedMethod(this, nameof(Remove));
    }
}
