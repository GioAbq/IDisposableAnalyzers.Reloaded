namespace IDisposableAnalyzers;

using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;

using Gu.Roslyn.AnalyzerExtensions;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal sealed class RecursiveValues : IEnumerator<ExpressionSyntax>
{
    private static readonly ConcurrentQueue<RecursiveValues> Cache = new();
    private readonly List<ExpressionSyntax> values = new();
    private readonly HashSet<SyntaxNode> checkedLocations = new();

    private int rawIndex = -1;
    private int recursiveIndex = -1;
    private IReadOnlyList<ExpressionSyntax> rawValues = null!;
    private SemanticModel semanticModel = null!;
    private CancellationToken cancellationToken;

    private RecursiveValues()
    {
    }

    object IEnumerator.Current => Current;

    public ExpressionSyntax Current => values[recursiveIndex];

    internal bool IsEmpty => rawValues.Count == 0;

    public bool MoveNext()
    {
        if (recursiveIndex < values.Count - 1)
        {
            recursiveIndex++;
            return true;
        }

        if (rawIndex < rawValues.Count - 1)
        {
            rawIndex++;
            if (!AddRecursiveValues(rawValues[rawIndex]))
            {
                return MoveNext();
            }

            recursiveIndex++;
            return true;
        }

        return false;
    }

    public void Reset()
    {
        recursiveIndex = -1;
    }

    public void Dispose()
    {
        values.Clear();
        checkedLocations.Clear();
        rawValues = null!;
        rawIndex = -1;
        recursiveIndex = -1;
        semanticModel = null!;
        cancellationToken = CancellationToken.None;
        Cache.Enqueue(this);
    }

    internal static RecursiveValues Borrow(IReadOnlyList<ExpressionSyntax> rawValues, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        var item = Cache.GetOrCreate(() => new RecursiveValues());
        item.rawValues = rawValues;
        item.semanticModel = semanticModel;
        item.cancellationToken = cancellationToken;
        return item;
    }

    private bool AddRecursiveValues(ExpressionSyntax assignedValue)
    {
        if (assignedValue.IsMissing ||
            !checkedLocations.Add(assignedValue))
        {
            return false;
        }

        if (assignedValue.Parent is ArgumentSyntax argument &&
            argument.RefOrOutKeyword.IsKind(SyntaxKind.OutKeyword))
        {
            if (assignedValue.TryFirstAncestor(out InvocationExpressionSyntax? invocation) &&
                semanticModel.TryGetSymbol(invocation, cancellationToken, out var target) &&
                target.TrySingleMethodDeclaration(cancellationToken, out var targetDeclaration))
            {
                if (targetDeclaration.TryFindParameter(argument, out var parameter) &&
                    semanticModel.TryGetSymbol(parameter, cancellationToken, out var parameterSymbol))
                {
                    using var walker = AssignedValueWalker.Borrow(parameterSymbol, semanticModel, cancellationToken);
                    walker.HandleInvoke(target, invocation.ArgumentList);
                    return AddManyRecursively(walker.Values);
                }

                return false;
            }

            values.Add(assignedValue);
            return true;
        }

        switch (assignedValue)
        {
            case ArrayCreationExpressionSyntax _:
            case DefaultExpressionSyntax _:
            case ElementAccessExpressionSyntax _:
            case ImplicitArrayCreationExpressionSyntax _:
            case InitializerExpressionSyntax _:
            case LiteralExpressionSyntax _:
            case ObjectCreationExpressionSyntax _:
            case TypeOfExpressionSyntax _:
                values.Add(assignedValue);
                return true;
            case BinaryExpressionSyntax { Left: { }, OperatorToken.ValueText: "as" } binary:
                return AddRecursiveValues(binary.Left);
            case BinaryExpressionSyntax { Left: { }, OperatorToken.ValueText: "??", Right: { } } binary:
                var left = AddRecursiveValues(binary.Left);
                var right = AddRecursiveValues(binary.Right);
                return left || right;
            case CastExpressionSyntax cast:
                return AddRecursiveValues(cast.Expression);
            case ConditionalExpressionSyntax { WhenTrue: { }, WhenFalse: { } } conditional:
                var whenTrue = AddRecursiveValues(conditional.WhenTrue);
                var whenFalse = AddRecursiveValues(conditional.WhenFalse);
                return whenTrue || whenFalse;
            case SwitchExpressionSyntax { Arms: { } arms }:
                var added = false;
                foreach (var arm in arms)
                {
                    added |= AddRecursiveValues(arm.Expression);
                }

                return added;
            case AwaitExpressionSyntax awaitExpression:
                using (var walker = ReturnValueWalker.Borrow(awaitExpression, ReturnValueSearch.RecursiveInside, semanticModel, cancellationToken))
                {
                    return AddManyRecursively(walker.Values);
                }

            case ConditionalAccessExpressionSyntax { WhenNotNull: { } whenNotNull }:
                return AddRecursiveValues(whenNotNull);
        }

        if (semanticModel.TryGetSymbol(assignedValue, cancellationToken, out var symbol))
        {
            switch (symbol)
            {
                case ILocalSymbol _:
                    using (var walker = AssignedValueWalker.Borrow(assignedValue, semanticModel, cancellationToken))
                    {
                        return AddManyRecursively(walker.Values);
                    }

                case IParameterSymbol _:
                    values.Add(assignedValue);
                    using (var walker = AssignedValueWalker.Borrow(assignedValue, semanticModel, cancellationToken))
                    {
                        return AddManyRecursively(walker.Values);
                    }

                case IFieldSymbol _:
                    values.Add(assignedValue);
                    return true;
                case IPropertySymbol property
                    when property is { ContainingType.MetadataName: "Task`1", MetadataName: "Result" } &&
                     assignedValue is MemberAccessExpressionSyntax { Expression: { } expression }:
                    return AddRecursiveValues(expression);
                case IMethodSymbol method
                    when method is { ContainingType.MetadataName: "TaskAwaiter`1", MetadataName: "GetResult" } &&
                         assignedValue is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Expression: InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Expression: { } expression, Name: IdentifierNameSyntax { Identifier.ValueText: "GetAwaiter" } } } } }:
                    return AddRecursiveValues(expression);
                case IMethodSymbol method
                    when method is { ContainingType.MetadataName: "Interlocked", MetadataName: "Exchange" } &&
                         assignedValue is InvocationExpressionSyntax { ArgumentList.Arguments: { Count: 2 } arguments }:
                    using (var walker = AssignedValueWalker.Borrow(arguments[0].Expression, semanticModel, cancellationToken))
                    {
                        return AddManyRecursively(walker.Values) &&
                               AddRecursiveValues(arguments[1].Expression);
                    }

                case IMethodSymbol { DeclaringSyntaxReferences.Length: 0 } method:
                    if (assignedValue is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Expression: { } parent } } &&
                        !parent.IsKind(SyntaxKind.IdentifierName) &&
                        !parent.IsKind(SyntaxKind.SimpleMemberAccessExpression) &&
                        Disposable.AssumeIsIdentity(method))
                    {
                        return AddRecursiveValues(parent);
                    }
                    else
                    {
                        values.Add(assignedValue);
                        return true;
                    }

                case IPropertySymbol { DeclaringSyntaxReferences.Length: 0 }:
                    values.Add(assignedValue);
                    return true;
                case IPropertySymbol _:
                case IMethodSymbol _:
                    using (var walker = ReturnValueWalker.Borrow(assignedValue, ReturnValueSearch.RecursiveInside, semanticModel, cancellationToken))
                    {
                        return AddManyRecursively(walker.Values);
                    }
            }
        }

        return false;
    }

    private bool AddManyRecursively(IReadOnlyList<ExpressionSyntax> newValues)
    {
        var addedAny = false;
        foreach (var value in newValues)
        {
            addedAny |= AddRecursiveValues(value);
        }

        return addedAny;
    }
}
