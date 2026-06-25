namespace IDisposableAnalyzers;

using Gu.Roslyn.AnalyzerExtensions;

internal class WinformsControlType : QualifiedType
{
    internal readonly QualifiedMethod Show;

    internal WinformsControlType()
        : base("System.Windows.Forms.Control")
    {
        Show = new QualifiedMethod(this, nameof(Show));
    }
}
