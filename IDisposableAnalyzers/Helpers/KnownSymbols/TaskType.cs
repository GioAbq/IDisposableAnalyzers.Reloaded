namespace IDisposableAnalyzers;

using Gu.Roslyn.AnalyzerExtensions;

internal class TaskType : QualifiedType
{
    internal readonly QualifiedMethod FromResult;
    internal readonly QualifiedMethod Run;
    internal readonly QualifiedMethod RunOfT;
    internal readonly QualifiedMethod ConfigureAwait;
    internal readonly QualifiedProperty CompletedTask;

    internal TaskType()
        : base("System.Threading.Tasks.Task")
    {
        FromResult = new QualifiedMethod(this, nameof(FromResult));
        Run = new QualifiedMethod(this, nameof(Run));
        RunOfT = new QualifiedMethod(this, $"{nameof(Run)}`1");
        ConfigureAwait = new QualifiedMethod(this, nameof(ConfigureAwait));
        CompletedTask = new QualifiedProperty(this, nameof(CompletedTask));
    }
}
