namespace IDisposableAnalyzers;

using System.Collections.Immutable;

using Gu.Roslyn.AnalyzerExtensions;

internal class IHostedServiceType : QualifiedType
{
    internal readonly QualifiedMethod StartAsync;
    internal readonly QualifiedMethod StopAsync;

    internal IHostedServiceType()
        : base("Microsoft.Extensions.Hosting.IHostedService")
    {
        var parameters = ImmutableArray.Create(QualifiedParameter.Create(new QualifiedType("System.Threading.CancellationToken")));
        StartAsync = new QualifiedOverload(this, nameof(StartAsync), parameters);
        StopAsync = new QualifiedOverload(this, nameof(StopAsync), parameters);
    }
}
