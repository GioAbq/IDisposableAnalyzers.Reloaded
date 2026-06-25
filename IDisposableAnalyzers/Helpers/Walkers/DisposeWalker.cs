namespace IDisposableAnalyzers;

using System.Collections.Generic;
using System.Threading;
using Gu.Roslyn.AnalyzerExtensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal sealed class DisposeWalker : ExecutionWalker<DisposeWalker>
{
    private readonly List<DisposeCall> invocations = new();
    private readonly List<IdentifierNameSyntax> identifiers = new();

    private DisposeWalker()
    {
        SearchScope = SearchScope.Instance;
    }

    internal IReadOnlyList<DisposeCall> Invocations => invocations;

    internal IReadOnlyList<IdentifierNameSyntax> Identifiers => identifiers;

    public override void VisitInvocationExpression(InvocationExpressionSyntax node)
    {
        if (DisposeCall.MatchAny(node, SemanticModel, CancellationToken) is { } dispose)
        {
            invocations.Add(dispose);
        }

        base.VisitInvocationExpression(node);
    }

    public override void VisitIdentifierName(IdentifierNameSyntax node)
    {
        identifiers.Add(node);
        base.VisitIdentifierName(node);
    }

    internal static DisposeWalker Borrow(INamedTypeSymbol type, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        if (type.IsAssignableTo(KnownSymbols.IDisposable, semanticModel.Compilation) &&
            DisposeMethod.FindFirst(type, semanticModel.Compilation, Search.Recursive) is { } disposeMethod &&
            disposeMethod.TrySingleDeclaration(cancellationToken, out MethodDeclarationSyntax? declaration))
        {
            return BorrowAndVisit(declaration, SearchScope.Instance, type, semanticModel, () => new DisposeWalker(), cancellationToken);
        }

        if (type.IsAssignableTo(KnownSymbols.IAsyncDisposable, semanticModel.Compilation) &&
            type.TryFindFirstMethod(x => x is { Parameters.Length: 0 } && x == KnownSymbols.IAsyncDisposable.DisposeAsync, out var disposeAsync) &&
            disposeAsync.TrySingleDeclaration(cancellationToken, out declaration))
        {
            return BorrowAndVisit(declaration, SearchScope.Instance, type, semanticModel, () => new DisposeWalker(), cancellationToken);
        }

        return Borrow(() => new DisposeWalker());
    }

    internal static DisposeWalker Borrow(IMethodSymbol disposeMethod, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        if (disposeMethod.TrySingleDeclaration(cancellationToken, out MethodDeclarationSyntax? declaration))
        {
            return BorrowAndVisit(declaration, SearchScope.Instance, semanticModel, cancellationToken, () => new DisposeWalker());
        }

        return Borrow(() => new DisposeWalker());
    }

    internal static DisposeWalker Borrow(MethodDeclarationSyntax disposeMethod, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        return BorrowAndVisit(disposeMethod, SearchScope.Instance, semanticModel, cancellationToken, () => new DisposeWalker());
    }

    internal bool IsMemberDisposed(ISymbol member)
    {
        foreach (var invocation in invocations)
        {
            if (invocation.IsDisposing(member, SemanticModel, CancellationToken))
            {
                return true;
            }
        }

        if (member is IPropertySymbol { OverriddenProperty: { } overridden })
        {
            return IsMemberDisposed(overridden);
        }

        foreach (var identifier in identifiers)
        {
            if (member.Name == identifier.Identifier.ValueText &&
                SemanticModel.TryGetSymbol(identifier, CancellationToken, out var candidate) &&
                SymbolComparer.Equal(member, candidate))
            {
                return true;
            }
        }

        return false;
    }

    protected override void Clear()
    {
        invocations.Clear();
        identifiers.Clear();
        base.Clear();
    }
}
