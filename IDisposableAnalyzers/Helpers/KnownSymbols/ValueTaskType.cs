namespace IDisposableAnalyzers;

using Gu.Roslyn.AnalyzerExtensions;

internal class ValueTaskType : QualifiedType
{
    internal readonly QualifiedMethod FromResult;
    internal readonly QualifiedMethod ConfigureAwait;
    internal readonly QualifiedProperty CompletedTask;

    internal ValueTaskType()
        : base("System.Threading.Tasks.ValueTask")
    {
        FromResult = new QualifiedMethod(this, nameof(FromResult));
        ConfigureAwait = new QualifiedMethod(this, nameof(ConfigureAwait));
        CompletedTask = new QualifiedProperty(this, nameof(CompletedTask));
    }
}
