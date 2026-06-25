namespace IDisposableAnalyzers;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;

using Gu.Roslyn.AnalyzerExtensions;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal sealed class ReturnValueWalker : PooledWalker<ReturnValueWalker>
{
    private readonly SmallSet<ExpressionSyntax> values = new();
    private readonly AssignedValueWalkers assignedValueWalkers = new();
    private ReturnValueSearch search;
    private Recursion recursion = null!;

    private ReturnValueWalker()
    {
    }

    internal IReadOnlyList<ExpressionSyntax> Values => values;

    public override void Visit(SyntaxNode? node)
    {
        if (node is null)
        {
            return;
        }

        switch (node.Kind())
        {
            case SyntaxKind.SimpleLambdaExpression:
            case SyntaxKind.ParenthesizedLambdaExpression:
            case SyntaxKind.AnonymousMethodExpression:
            case SyntaxKind.LocalFunctionStatement:
                return;
            default:
                base.Visit(node);
                break;
        }
    }

    public override void VisitReturnStatement(ReturnStatementSyntax node)
    {
        if (node.Expression is { } expression)
        {
            AddReturnValue(expression);
        }
    }

    public override void VisitArrowExpressionClause(ArrowExpressionClauseSyntax node)
    {
        AddReturnValue(node.Expression);
    }

    internal static ReturnValueWalker Borrow(SyntaxNode node, ReturnValueSearch search, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        var walker = Borrow(() => new ReturnValueWalker());
        walker.search = search;
        if (Recursion.Borrow(node, semanticModel, cancellationToken) is { } recursion)
        {
            walker.recursion = recursion;
            switch (node)
            {
                case InvocationExpressionSyntax invocation
                    when walker.recursion.Method(invocation) is { } target:
                    walker.HandleInvocation(target);
                    break;
                case AwaitExpressionSyntax awaitExpression:
                    walker.HandleAwait(awaitExpression);
                    break;
                case LambdaExpressionSyntax { Body: ExpressionSyntax expression }:
                    walker.AddReturnValue(expression);
                    break;
                case LambdaExpressionSyntax { Body: { } body }:
                    walker.Visit(body);
                    break;
                case ExpressionSyntax expression
                    when walker.recursion.PropertyGet(expression) is { } propertyGet:
                    walker.HandlePropertyGet(propertyGet);
                    break;
                case LocalFunctionStatementSyntax { ExpressionBody.Expression: { } expression }:
                    walker.AddReturnValue(expression);
                    break;
                case LocalFunctionStatementSyntax { Body: { } body }:
                    walker.Visit(body);
                    break;
                default:
                    walker.Visit(node);
                    break;
            }
        }

        return walker;
    }

    protected override void Clear()
    {
        values.Clear();
        assignedValueWalkers.Clear();
        //// ReSharper disable once ConstantConditionalAccessQualifier can be null due to hack
        recursion?.Dispose();
        recursion = null!;
    }

    private void HandleInvocation(Target<InvocationExpressionSyntax, IMethodSymbol, SyntaxNode> target)
    {
        if (target is { Declaration: { } })
        {
            using var recursive = Recursive(target);
            foreach (var value in recursive.values)
            {
                AddReturnValue(value, target);
            }

            values.RemoveAll(x => IsParameter(x));

            bool IsParameter(ExpressionSyntax x)
            {
                return x is IdentifierNameSyntax { Identifier.ValueText: { } name } &&
                       target.Symbol.TryFindParameter(name, out _);
            }
        }
        else
        {
            _ = values.Add(target.Source);
        }
    }

    private void HandlePropertyGet(Target<ExpressionSyntax, IMethodSymbol, SyntaxNode> target)
    {
        if (target is { Declaration: { } })
        {
            using var recursive = Recursive(target);
            foreach (var value in recursive.values)
            {
                AddReturnValue(value);
            }

            values.RemoveAll(x => ShouldRemove(x));

            bool ShouldRemove(ExpressionSyntax x)
            {
                return x == target.Source;
            }
        }
        else
        {
            _ = values.Add(target.Source);
        }
    }

    private void HandleAwait(AwaitExpressionSyntax awaitExpression)
    {
        if (awaitExpression.Expression is { } awaited)
        {
            foreach (var e in Await(awaited))
            {
                AddReturnValue(e);
            }
        }

        IEnumerable<ExpressionSyntax> Await(ExpressionSyntax expression)
        {
            switch (expression)
            {
                case InvocationExpressionSyntax candidate
                    when IDisposableAnalyzers.Await.ConfigureAwait(candidate) is { } inner:
                    foreach (var e in Await(inner))
                    {
                        yield return e;
                    }

                    break;
                case InvocationExpressionSyntax candidate
                    when IDisposableAnalyzers.Await.TaskRun(candidate, recursion.SemanticModel, recursion.CancellationToken) is { } lambda:
                    if (lambda is { ExpressionBody: { } expressionBody })
                    {
                        yield return expressionBody;
                    }
                    else
                    {
                        using var recursive = Recursive(new Target<LambdaExpressionSyntax, ISymbol, SyntaxNode>(lambda, null!, lambda.Body));
                        foreach (var inner in recursive.values)
                        {
                            yield return inner;
                        }
                    }

                    break;
                case InvocationExpressionSyntax candidate
                    when IDisposableAnalyzers.Await.TaskFromResult(candidate, recursion.SemanticModel, recursion.CancellationToken) is { } result:
                    yield return result;
                    break;
                case InvocationExpressionSyntax candidate
                    when recursion.Method(candidate) is { Declaration: { } } target:
                    {
                        using var recursive = Recursive(target);
                        foreach (var value in recursive.values)
                        {
                            if (target.Symbol.IsAsync)
                            {
                                AddReturnValue(value, target);
                            }
                            else
                            {
                                foreach (var e in Await(value))
                                {
                                    AddReturnValue(e, target);
                                }
                            }
                        }

                        values.RemoveAll(x => IsParameter(x));

                        bool IsParameter(ExpressionSyntax x)
                        {
                            return x is IdentifierNameSyntax { Identifier.ValueText: { } name } &&
                                   target.Symbol.TryFindParameter(name, out _);
                        }
                    }

                    break;
                default:
                    yield return expression;
                    break;
            }
        }
    }

    private void AddReturnValue(ExpressionSyntax value)
    {
        if (search.IsEither(ReturnValueSearch.Recursive, ReturnValueSearch.RecursiveInside))
        {
            switch (value)
            {
                case AwaitExpressionSyntax awaitExpression:
                    HandleAwait(awaitExpression);
                    break;
                case ConditionalExpressionSyntax ternary:
                    AddReturnValue(ternary.WhenTrue);
                    AddReturnValue(ternary.WhenFalse);
                    break;
                case BinaryExpressionSyntax { OperatorToken.ValueText: "??" } coalesce:
                    AddReturnValue(coalesce.Left);
                    AddReturnValue(coalesce.Right);
                    break;
                case BinaryExpressionSyntax { OperatorToken.ValueText: "as" } coalesce:
                    AddReturnValue(coalesce.Left);
                    break;
                case CastExpressionSyntax cast:
                    AddReturnValue(cast.Expression);
                    break;
                case SwitchExpressionSyntax { Arms: { } arms }:
                    foreach (var arm in arms)
                    {
                        AddReturnValue(arm.Expression);
                    }

                    break;
                case InvocationExpressionSyntax invocation:
                    switch (recursion.Method(invocation))
                    {
                        case { Declaration: { } } target:
                            HandleInvocation(target);
                            break;
                        case { }:
                            _ = values.Add(invocation);
                            break;
                        case null
                            when recursion.SemanticModel.GetSymbolSafe(invocation, recursion.CancellationToken) is { DeclaringSyntaxReferences.Length: 0 }:
                            _ = values.Add(invocation);
                            break;
                    }

                    break;
                case { } expression
                    when recursion.PropertyGet(expression) is { } propertyGet:
                    HandlePropertyGet(propertyGet);
                    break;
                case IdentifierNameSyntax identifierName
                    when recursion.SemanticModel.TryGetSymbol(identifierName, recursion.CancellationToken, out var candidate) &&
                         candidate.IsEither<ILocalSymbol, IParameterSymbol>():
                    if (assignedValueWalkers.TryGetValue(identifierName, out _))
                    {
                        _ = values.Add(value);
                        return;
                    }

                    var walker = AssignedValueWalker.Borrow(value, recursion.SemanticModel, recursion.CancellationToken);
                    assignedValueWalkers.Add(identifierName, walker);
                    if (walker.Values.Count == 0)
                    {
                        _ = values.Add(value);
                    }
                    else
                    {
                        foreach (var assignment in walker.Values)
                        {
                            AddReturnValue(assignment);
                        }
                    }

                    break;

                default:
                    values.Add(value);
                    break;
            }
        }
        else
        {
            _ = values.Add(value);
        }
    }

    private void AddReturnValue(ExpressionSyntax value, Target<InvocationExpressionSyntax, IMethodSymbol, SyntaxNode> target)
    {
        if (value == target.Source)
        {
            return;
        }

        if (value is IdentifierNameSyntax identifierName &&
            target.Symbol.TryFindParameter(identifierName.Identifier.ValueText, out var parameter))
        {
            if (search != ReturnValueSearch.RecursiveInside &&
                target.Source.TryFindArgument(parameter, out var argument))
            {
                AddReturnValue(argument.Expression);
                return;
            }

            if (parameter.HasExplicitDefaultValue &&
                parameter.TrySingleDeclaration(recursion.CancellationToken, out var parameterDeclaration) &&
                parameterDeclaration is { Default.Value: { } defaultValue })
            {
                AddReturnValue(defaultValue);
                return;
            }
        }

        AddReturnValue(value);
    }

    private ReturnValueWalker Recursive<TSource, TSymbol, TDeclaration>(Target<TSource, TSymbol, TDeclaration> target)
        where TSource : SyntaxNode
        where TSymbol : ISymbol
        where TDeclaration : SyntaxNode
    {
        if (target.Declaration is null)
        {
            throw new InvalidOperationException("Only call this when symbol has declaration.");
        }

        var walker = Borrow(() => new ReturnValueWalker());
        walker.search = search == ReturnValueSearch.RecursiveInside ? ReturnValueSearch.Recursive : search;
        walker.recursion = recursion;
        switch (target.Declaration)
        {
            case LocalFunctionStatementSyntax { ExpressionBody: { } expressionBody }:
                walker.Visit(expressionBody);
                break;
            case LocalFunctionStatementSyntax { Body: { } body }:
                walker.Visit(body);
                break;
            default:
                walker.Visit(target.Declaration);
                break;
        }

        walker.recursion = null!;
        return walker;
    }

    private class AssignedValueWalkers
    {
        private readonly Dictionary<IdentifierNameSyntax, AssignedValueWalker> map = new();

        internal void Add(IdentifierNameSyntax location, AssignedValueWalker walker)
        {
            map.Add(location, walker);
        }

        internal bool TryGetValue(IdentifierNameSyntax location, [NotNullWhen(true)] out AssignedValueWalker? walker)
        {
            return map.TryGetValue(location, out walker);
        }

        internal void Clear()
        {
            foreach (var walker in map.Values)
            {
                ((IDisposable)walker)?.Dispose();
            }

            map.Clear();
        }
    }
}
