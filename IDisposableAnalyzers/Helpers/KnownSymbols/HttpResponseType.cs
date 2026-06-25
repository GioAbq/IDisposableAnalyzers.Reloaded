namespace IDisposableAnalyzers;

using Gu.Roslyn.AnalyzerExtensions;

internal class HttpResponseType : QualifiedType
{
    internal readonly QualifiedMethod RegisterForDispose;
    internal readonly QualifiedMethod RegisterForDisposeAsync;

    internal HttpResponseType()
        : base("Microsoft.AspNetCore.Http.HttpResponse")
    {
        RegisterForDispose = new QualifiedMethod(this, nameof(RegisterForDispose));
        RegisterForDisposeAsync = new QualifiedMethod(this,  nameof(RegisterForDisposeAsync));
    }
}
