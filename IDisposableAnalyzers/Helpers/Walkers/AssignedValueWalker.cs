namespace IDisposableAnalyzers;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;

using Gu.Roslyn.AnalyzerExtensions;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal sealed class AssignedValueWalker : PooledWalker<AssignedValueWalker>
{
    private readonly List<ExpressionSyntax> values = new();
    private readonly List<ExpressionSyntax> outValues = new();
    private readonly MemberWalkers memberWalkers = new();
#pragma warning disable RS1024 // Compare symbols correctly
    private readonly HashSet<IParameterSymbol> refParameters = new(ParameterSymbolComparer.Default);
    private readonly HashSet<IParameterSymbol> outParameters = new(ParameterSymbolComparer.Default);
#pragma warning restore RS1024 // Compare symbols correctly
    private readonly PublicMemberWalker publicMemberWalker;
    private readonly CtorArgWalker ctorArgWalker;

    private Context context;
    private SemanticModel semanticModel = null!;
    private CancellationToken cancellationToken;

    private AssignedValueWalker()
    {
        publicMemberWalker = new PublicMemberWalker(this);
        ctorArgWalker = new CtorArgWalker(this);
    }

    internal ISymbol CurrentSymbol { get; private set; } = null!;

    internal IReadOnlyList<ExpressionSyntax> Values => values;

    public override void Visit(SyntaxNode? node)
    {
        if (node is { } &&
            context.ShouldVisit(node))
        {
            base.Visit(node);
        }
        else
        {
            // ReSharper disable once RedundantJumpStatement for debugging, useful to set bp here.
            return;
        }
    }

    public override void VisitVariableDeclarator(VariableDeclaratorSyntax node)
    {
        if (node is { Initializer.Value: { } value })
        {
            HandleAssignedValue(node, value);
        }

        base.VisitVariableDeclarator(node);
    }

    public override void VisitConstructorDeclaration(ConstructorDeclarationSyntax node)
    {
        if (node.Initializer is null &&
            semanticModel.TryGetSymbol(node, cancellationToken, out var ctor) &&
            ctor.ContainingType is { BaseType: { } baseType } &&
            Constructor.TryFindDefault(baseType, Search.Recursive, out var baseCtor))
        {
            HandleInvoke(baseCtor, null);
        }
        else if (node.Initializer is { } initializer &&
                 semanticModel.TryGetSymbol(initializer, cancellationToken, out var chained))
        {
            HandleInvoke(chained, node.Initializer.ArgumentList);
        }

        base.VisitConstructorDeclaration(node);
    }

    public override void VisitAssignmentExpression(AssignmentExpressionSyntax node)
    {
        HandleAssignedValue(node.Left, node.Right);
        base.VisitAssignmentExpression(node);
    }

    public override void VisitPrefixUnaryExpression(PrefixUnaryExpressionSyntax node)
    {
        switch (node.Kind())
        {
            case SyntaxKind.LogicalNotExpression:
                break;
            default:
                HandleAssignedValue(node.Operand, node);
                break;
        }

        base.VisitPrefixUnaryExpression(node);
    }

    public override void VisitPostfixUnaryExpression(PostfixUnaryExpressionSyntax node)
    {
        HandleAssignedValue(node.Operand, node);
        base.VisitPostfixUnaryExpression(node);
    }

    public override void VisitInvocationExpression(InvocationExpressionSyntax node)
    {
        if (semanticModel.TryGetSymbol(node, cancellationToken, out var method))
        {
            base.VisitInvocationExpression(node);
            if (context.Node is ElementAccessExpressionSyntax &&
                method.Name == "Add" &&
                MemberPath.TrySingle(node, out var memberIdentifier) &&
                memberIdentifier.Parent is IdentifierNameSyntax member &&
                semanticModel.TryGetSymbol(member, cancellationToken, out var memberSymbol) &&
                SymbolComparer.Equal(memberSymbol, CurrentSymbol))
            {
                if (method.Parameters.TrySingle(out var parameter) &&
                    node.TryFindArgument(parameter, out var argument))
                {
                    values.Add(argument.Expression);
                }
                else if (method.Parameters.Length == 2 &&
                         method.ContainingType.IsAssignableTo(KnownSymbols.IDictionary, semanticModel.Compilation) &&
                         method.TryFindParameter("value", out parameter) &&
                         node.TryFindArgument(parameter, out argument))
                {
                    values.Add(argument.Expression);
                }
            }

            HandleInvoke(method, node.ArgumentList);
        }
    }

    public override void VisitElementAccessExpression(ElementAccessExpressionSyntax node)
    {
        if (node.Parent is AssignmentExpressionSyntax assignment &&
            context.Node is ElementAccessExpressionSyntax &&
            semanticModel.TryGetSymbol(node.Expression, cancellationToken, out var symbol) &&
            SymbolComparer.Equal(symbol, CurrentSymbol))
        {
            values.Add(assignment.Right);
            base.VisitElementAccessExpression(node);
        }
    }

    public override void VisitIsPatternExpression(IsPatternExpressionSyntax node)
    {
        HandleAssignedValue(node.Pattern, node.Expression);
        base.VisitIsPatternExpression(node);
    }

    public override void VisitCasePatternSwitchLabel(CasePatternSwitchLabelSyntax node)
    {
        if (node.Parent is SwitchSectionSyntax { Parent: SwitchStatementSyntax switchStatement })
        {
            HandleAssignedValue(node.Pattern, switchStatement.Expression);
        }

        base.VisitCasePatternSwitchLabel(node);
    }

    internal static AssignedValueWalker Borrow(IPropertySymbol property, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        if (property.TrySingleDeclaration(cancellationToken, out var declaration) &&
            declaration.Parent is TypeDeclarationSyntax typeDeclaration)
        {
            return BorrowCore(property, typeDeclaration, semanticModel, cancellationToken);
        }

        return Borrow(() => new AssignedValueWalker());
    }

    internal static AssignedValueWalker Borrow(IFieldSymbol field, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        if (field.TrySingleDeclaration(cancellationToken, out var declaration) &&
            declaration.Parent is TypeDeclarationSyntax typeDeclaration)
        {
            return BorrowCore(field, typeDeclaration, semanticModel, cancellationToken);
        }

        return Borrow(() => new AssignedValueWalker());
    }

    internal static AssignedValueWalker Borrow(ExpressionSyntax value, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        if (value is ElementAccessExpressionSyntax { Expression: { } expression } elementAccess &&
            semanticModel.TryGetSymbol(expression, cancellationToken, out var symbol))
        {
            return BorrowCore(symbol, elementAccess, semanticModel, cancellationToken);
        }

        if (semanticModel.TryGetSymbol(value, cancellationToken, out symbol))
        {
            return BorrowCore(symbol, value, semanticModel, cancellationToken);
        }

        return Borrow(() => new AssignedValueWalker());
    }

    internal static AssignedValueWalker Borrow(ISymbol symbol, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        switch (symbol)
        {
            case IFieldSymbol field:
                return Borrow(field, semanticModel, cancellationToken);
            case IPropertySymbol property:
                return Borrow(property, semanticModel, cancellationToken);
            case ILocalSymbol _:
            case IParameterSymbol _:
                if (symbol.TrySingleDeclaration(cancellationToken, out SyntaxNode? declaration) &&
                    declaration.TryFirstAncestor(out MemberDeclarationSyntax? memberDeclaration))
                {
                    return BorrowCore(symbol, memberDeclaration, semanticModel, cancellationToken);
                }

                break;
        }

        return Borrow(() => new AssignedValueWalker());
    }

    internal static AssignedValueWalker Borrow(ISymbol symbol, ExpressionSyntax context, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        return BorrowCore(symbol, context, semanticModel, cancellationToken);
    }

    internal void HandleInvoke(IMethodSymbol method, ArgumentListSyntax? argumentList)
    {
        if (method.Parameters.TryFirst(x => x.RefKind != RefKind.None, out _) ||
            CurrentSymbol.ContainingType?.IsAssignableTo(method.ContainingType, semanticModel.Compilation) == true)
        {
            if (TryGetWalker(out var walker))
            {
                foreach (var value in walker!.values)
                {
                    values.Add(GetArgumentValue(value));
                }

                foreach (var outValue in walker.outValues)
                {
                    values.Add(GetArgumentValue(outValue));
                }
            }
            else if (argumentList != null)
            {
                foreach (var outParameter in outParameters)
                {
                    foreach (var argument in argumentList.Arguments)
                    {
                        if (argument.RefOrOutKeyword.IsKind(SyntaxKind.OutKeyword) &&
                            argument.Expression is IdentifierNameSyntax identifierName &&
                            identifierName.Identifier.Text == outParameter.Name)
                        {
                            outValues.Add(GetArgumentValue(argument.Expression));
                        }
                    }
                }

                if (CurrentSymbol.IsEitherKind(SymbolKind.Local, SymbolKind.Parameter))
                {
                    foreach (var argument in argumentList.Arguments)
                    {
                        if (argument.Expression is IdentifierNameSyntax identifierName &&
                            identifierName.Identifier.Text == CurrentSymbol.Name &&
                            argument.RefOrOutKeyword.IsEither(SyntaxKind.RefKeyword, SyntaxKind.OutKeyword))
                        {
                            values.Add(GetArgumentValue(argument.Expression));
                        }
                    }
                }
            }
        }

        bool TryGetWalker(out AssignedValueWalker? result)
        {
            result = null;
            if (TryGetKey(out var key))
            {
                if (memberWalkers.TryGetValue(key!, out result))
                {
                    return false;
                }

                if (method.TrySingleDeclaration(cancellationToken, out BaseMethodDeclarationSyntax? declaration))
                {
                    result = Borrow(() => new AssignedValueWalker());
                    memberWalkers.Add(key!, result);
                    result.CurrentSymbol = CurrentSymbol;
                    result.semanticModel = semanticModel;
                    result.cancellationToken = cancellationToken;
                    result.context = context.Node.TryFirstAncestor<ConstructorDeclarationSyntax>(out _)
                        ? context
                        : new Context(declaration, null);
                    result.memberWalkers.Parent = memberWalkers;
                    if (argumentList != null)
                    {
                        foreach (var argument in argumentList.Arguments)
                        {
                            if (argument.RefOrOutKeyword.IsKind(SyntaxKind.RefKeyword) &&
                                TryGetMatchingParameter(argument, out var parameter))
                            {
                                result.refParameters.Add(parameter!);
                            }
                            else if (argument.RefOrOutKeyword.IsKind(SyntaxKind.OutKeyword) &&
                                     TryGetMatchingParameter(argument, out parameter))
                            {
                                result.outParameters.Add(parameter!);
                            }
                        }
                    }

                    result.Visit(declaration);
                }
            }

            return result != null;

            bool TryGetMatchingParameter(ArgumentSyntax argument, out IParameterSymbol? parameter)
            {
                parameter = null;
                if (semanticModel.TryGetSymbol(argument.Expression, cancellationToken, out var candidate))
                {
                    if (SymbolComparer.Equal(candidate, CurrentSymbol))
                    {
                        return method.TryFindParameter(argument, out parameter);
                    }

                    if (candidate is IParameterSymbol p &&
                        (refParameters.Contains(p) ||
                         outParameters.Contains(p)))
                    {
                        return method.TryFindParameter(argument, out parameter);
                    }
                }

                return false;
            }

            bool TryGetKey(out SyntaxNode? node)
            {
                if (argumentList != null)
                {
                    node = argumentList;
                    return true;
                }

                return method.TrySingleDeclaration(cancellationToken, out node);
            }
        }

        ExpressionSyntax GetArgumentValue(ExpressionSyntax value)
        {
            if (value is IdentifierNameSyntax identifierName &&
                method.TryFindParameter(identifierName.Identifier.ValueText, out var parameter) &&
                parameter.RefKind != RefKind.Out)
            {
                if (argumentList != null &&
                    argumentList.TryFind(parameter, out var argument))
                {
                    return argument.Expression;
                }

                if (parameter.HasExplicitDefaultValue &&
                    parameter.TrySingleDeclaration(cancellationToken, out var parameterDeclaration) &&
                    parameterDeclaration is { Default.Value: { } defaultValue })
                {
                    return defaultValue;
                }
            }

            return value;
        }
    }

    internal void RemoveAll(Predicate<ExpressionSyntax> match)
    {
        values.RemoveAll(match);
    }

    protected override void Clear()
    {
        values.Clear();
        outValues.Clear();
        refParameters.Clear();
        outParameters.Clear();
        CurrentSymbol = null!;
        context = default;
        semanticModel = null!;
        cancellationToken = CancellationToken.None;
        memberWalkers.Clear();
    }

    private static AssignedValueWalker BorrowCore(ISymbol symbol, SyntaxNode context, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        var pooled = Borrow(() => new AssignedValueWalker());
        pooled.CurrentSymbol = symbol;
        pooled.context = Context.Create(context, symbol, cancellationToken);
        pooled.semanticModel = semanticModel;
        pooled.cancellationToken = cancellationToken;
        pooled.Run();
        pooled.values.PurgeDuplicates();
        return pooled;
    }

    private void Run()
    {
        System.Diagnostics.Debug.Assert(CurrentSymbol is { }, "this.CurrentSymbol is { }");
        if (CurrentSymbol is ILocalSymbol local &&
            local.TrySingleDeclaration(cancellationToken, out var declaration) &&
            Scope(declaration) is { } localScope)
        {
            Visit(localScope);
        }
        else if (CurrentSymbol.Kind == SymbolKind.Discard &&
                 Scope(context.Node) is { } discardScope)
        {
            Visit(discardScope);
        }
        else if (CurrentSymbol.Kind == SymbolKind.Parameter &&
                 Scope(context.Node) is { } parameterScope)
        {
            Visit(parameterScope);
        }
        else if (CurrentSymbol.IsEitherKind(SymbolKind.Field, SymbolKind.Property) &&
                 context.Node.TryFirstAncestorOrSelf(out TypeDeclarationSyntax? containingTypeDeclaration) &&
                 semanticModel.GetNamedType(containingTypeDeclaration, cancellationToken) is { } containingType)
        {
            if (CurrentSymbol is IFieldSymbol &&
                CurrentSymbol.TrySingleDeclaration(cancellationToken, out FieldDeclarationSyntax? fieldDeclarationSyntax))
            {
                Visit(fieldDeclarationSyntax);
            }
            else if (CurrentSymbol is IPropertySymbol &&
                     CurrentSymbol.TrySingleDeclaration(cancellationToken, out PropertyDeclarationSyntax? propertyDeclaration) &&
                     propertyDeclaration.Initializer != null)
            {
                values.Add(propertyDeclaration.Initializer.Value);
            }

            if (context.Node.TryFirstAncestorOrSelf<ConstructorDeclarationSyntax>(out var contextCtor))
            {
                Visit(contextCtor);
                if (contextCtor.ParameterList is { Parameters.Count: > 0 } parameterList &&
                    semanticModel.TryGetSymbol(contextCtor, cancellationToken, out var contextCtorSymbol))
                {
                    using var ctorWalker = ConstructorsWalker.Borrow(containingTypeDeclaration, semanticModel, cancellationToken);
                    foreach (var creation in ctorWalker.ObjectCreations)
                    {
                        ctorArgWalker.Visit(creation);
                    }

                    using var recursion = Recursion.Borrow(containingType, semanticModel, cancellationToken);
                    foreach (var ctor in ctorWalker.NonPrivateCtors)
                    {
                        if (ctor.Initializes(contextCtorSymbol, recursion))
                        {
                            ctorArgWalker.Visit(ctor);
                        }
                    }

                    if (contextCtor.Modifiers.Any(SyntaxKind.PrivateKeyword))
                    {
                        values.RemoveAll(
                            x => x is IdentifierNameSyntax identifierName &&
                                 x.TryFirstAncestorOrSelf<ConstructorDeclarationSyntax>(out var ctor) &&
                                 ctor == contextCtor &&
                                 parameterList.TryFind(identifierName.Identifier.ValueText, out _));
                    }
                }
            }
            else
            {
                using var ctorWalker = ConstructorsWalker.Borrow(containingTypeDeclaration, semanticModel, cancellationToken);
                foreach (var creation in ctorWalker.ObjectCreations)
                {
                    if (semanticModel.GetSymbolSafe(creation, cancellationToken) is { } method)
                    {
                        HandleInvoke(method, creation.ArgumentList);
                    }

                    VisitObjectCreationExpression(creation);
                }

                foreach (var ctor in ctorWalker.NonPrivateCtors)
                {
                    Visit(ctor);
                }
            }

            if (CurrentSymbol is IFieldSymbol { IsReadOnly: false } or IPropertySymbol { IsReadOnly: false })
            {
                if (Scope(context.Node) is { } and not ConstructorDeclarationSyntax)
                {
                    while (containingType != null &&
                           containingType.IsAssignableTo(CurrentSymbol.ContainingType, semanticModel.Compilation))
                    {
                        foreach (var reference in containingType.DeclaringSyntaxReferences)
                        {
                            publicMemberWalker.Visit((TypeDeclarationSyntax)reference.GetSyntax(cancellationToken));
                        }

                        containingType = containingType.BaseType;
                    }
                }
            }
        }

        SyntaxNode? Scope(SyntaxNode location)
        {
            if (location is SingleVariableDesignationSyntax designation &&
                context.Node is ExpressionSyntax expression &&
                expression.Kind() != SyntaxKind.DeclarationExpression &&
                expression.Contains(designation))
            {
                return null;
            }

            return (SyntaxNode?)location.FirstAncestorOrSelf<AnonymousFunctionExpressionSyntax>() ??
                                location.FirstAncestorOrSelf<MemberDeclarationSyntax>();
        }
    }

    private void HandleAssignedValue(SyntaxNode assigned, ExpressionSyntax value)
    {
        if (assigned is VariableDeclaratorSyntax declarator &&
            declarator.Identifier.ValueText != CurrentSymbol.Name)
        {
            return;
        }

        if (CurrentSymbol.IsEitherKind(SymbolKind.Local, SymbolKind.Parameter) &&
            assigned is DeclarationPatternSyntax { Designation: SingleVariableDesignationSyntax singleVariableDesignation } &&
            singleVariableDesignation.Identifier.ValueText == CurrentSymbol.Name)
        {
            values.Add(value);
            return;
        }

        if (CurrentSymbol.IsEitherKind(SymbolKind.Local, SymbolKind.Parameter) &&
            assigned is MemberAccessExpressionSyntax)
        {
            return;
        }

        if (context.Node is ElementAccessExpressionSyntax)
        {
            switch (value)
            {
                case ArrayCreationExpressionSyntax arrayCreation:
                    {
                        if (arrayCreation.Initializer is null)
                        {
                            return;
                        }

                        foreach (var item in arrayCreation.Initializer.Expressions)
                        {
                            values.Add(item);
                        }
                    }

                    break;

                case ObjectCreationExpressionSyntax objectCreation:
                    {
                        if (objectCreation.Initializer is null)
                        {
                            return;
                        }

                        foreach (var item in objectCreation.Initializer.Expressions)
                        {
                            if (item is InitializerExpressionSyntax kvp)
                            {
                                if (kvp.Expressions.Count == 2)
                                {
                                    values.Add(kvp.Expressions[1]);
                                }
                            }
                            else if (item is AssignmentExpressionSyntax assignment)
                            {
                                values.Add(assignment.Right);
                            }
                            else
                            {
                                values.Add(item);
                            }
                        }
                    }

                    break;

                case InitializerExpressionSyntax initializer:
                    {
                        foreach (var item in initializer.Expressions)
                        {
                            values.Add(item);
                        }
                    }

                    break;
                default:
                    return;
            }

            return;
        }

        if (TryGetSetterWalker(out var setterWalker))
        {
            foreach (var nested in setterWalker!.values)
            {
                if (nested is IdentifierNameSyntax identifierName &&
                    identifierName.Identifier.ValueText == "value")
                {
                    values.Add(value);
                }
                else
                {
                    values.Add(nested);
                }
            }

            return;
        }

        if (semanticModel.TryGetSymbol(assigned, cancellationToken, out ISymbol? assignedSymbol))
        {
            if (assignedSymbol.IsEquivalentTo(CurrentSymbol))
            {
                values.Add(value);
            }

            if (assignedSymbol is IParameterSymbol parameter)
            {
                if (outParameters.Contains(parameter))
                {
                    outValues.Add(value);
                }

                if (refParameters.Contains(parameter))
                {
                    values.Add(value);
                }
            }
        }

        bool TryGetSetterWalker(out AssignedValueWalker? walker)
        {
            walker = null;
            if (!CurrentSymbol.IsEitherKind(SymbolKind.Field, SymbolKind.Property))
            {
                return false;
            }

            if (TryGetProperty(out var property))
            {
                if (memberWalkers.TryGetValue(value, out walker))
                {
                    return false;
                }

                if (property!.TrySingleDeclaration(cancellationToken, out var declaration) &&
                    declaration.TryGetSetter(out var setter))
                {
                    walker = Borrow(() => new AssignedValueWalker());
                    memberWalkers.Add(value, walker);
                    walker.CurrentSymbol = CurrentSymbol;
                    walker.semanticModel = semanticModel;
                    walker.cancellationToken = cancellationToken;
                    walker.context = new Context(setter, null);
                    walker.memberWalkers.Parent = memberWalkers;
                    walker.Visit(setter);
                }
            }

            return walker != null;

            bool TryGetProperty(out IPropertySymbol? result)
            {
                result = null;
                return assigned is ExpressionSyntax assignedExpression &&
                       MemberPath.TrySingle(assignedExpression, out var assignedMember) &&
                       assignedMember.ValueText != CurrentSymbol.Name &&
                       CurrentSymbol.ContainingType.TryFindPropertyRecursive(assignedMember.ValueText, out result);
            }
        }
    }

    private readonly struct Context
    {
        internal readonly SyntaxNode Node;
        private readonly StatementSyntax? stopAt;

        internal Context(SyntaxNode node, StatementSyntax? stopAt)
        {
            Node = node;
            this.stopAt = stopAt;
        }

        internal static Context Create(SyntaxNode node, ISymbol symbol, CancellationToken cancellationToken)
        {
            return new Context(node, GetStopAt(node, symbol, cancellationToken));
        }

        internal bool ShouldVisit(SyntaxNode node)
        {
            if (stopAt is { } stopAtStatement &&
                node is StatementSyntax statement)
            {
                return statement.IsExecutedBefore(stopAtStatement) != ExecutedBefore.No;
            }

            return true;
        }

        private static StatementSyntax? GetStopAt(SyntaxNode? location, ISymbol symbol, CancellationToken cancellationToken)
        {
            if (location is null)
            {
                return null;
            }

            if (symbol.IsEitherKind(SymbolKind.Field, SymbolKind.Property) &&
                !location.TryFirstAncestor<ConstructorDeclarationSyntax>(out _))
            {
                return null;
            }

            if (location.TryFirstAncestor(out AnonymousFunctionExpressionSyntax? anonymous) &&
                !IsDeclaredIn(anonymous) &&
                anonymous.TryFirstAncestor(out StatementSyntax? statement))
            {
                return Next(statement);
            }

            if (location.Parent is ArgumentSyntax argument &&
                !argument.RefOrOutKeyword.IsKind(SyntaxKind.None) &&
                location.TryFirstAncestor(out statement))
            {
                return Next(statement);
            }

            return location.FirstAncestorOrSelf<StatementSyntax>();

            bool IsDeclaredIn(AnonymousFunctionExpressionSyntax lambda)
            {
                if (symbol is ILocalSymbol local &&
                    local.TrySingleDeclaration(cancellationToken, out var declaration))
                {
                    return lambda.Contains(declaration);
                }

                return false;
            }

            static StatementSyntax? Next(StatementSyntax current)
            {
                if (current.Parent is BlockSyntax block &&
                    block.Statements.TryElementAt(block.Statements.IndexOf(current) + 1, out var next))
                {
                    return next;
                }

                return null;
            }
        }
    }

    private class PublicMemberWalker : CSharpSyntaxWalker
    {
        private readonly AssignedValueWalker inner;

        internal PublicMemberWalker(AssignedValueWalker inner)
        {
            this.inner = inner;
        }

        public override void VisitConstructorDeclaration(ConstructorDeclarationSyntax node)
        {
            // Don't walk ctor.
        }

        public override void VisitPropertyDeclaration(PropertyDeclarationSyntax node)
        {
            if (!node.Modifiers.Any(SyntaxKind.PrivateKeyword))
            {
                base.VisitPropertyDeclaration(node);
            }
        }

        public override void VisitMethodDeclaration(MethodDeclarationSyntax node)
        {
            if (!node.Modifiers.Any(SyntaxKind.PrivateKeyword))
            {
                inner.VisitMethodDeclaration(node);
            }
        }

        public override void VisitAccessorDeclaration(AccessorDeclarationSyntax node)
        {
            if (!node.Modifiers.Any(SyntaxKind.PrivateKeyword))
            {
                inner.VisitAccessorDeclaration(node);
            }
        }

        public override void VisitArrowExpressionClause(ArrowExpressionClauseSyntax node)
        {
            inner.VisitArrowExpressionClause(node);
        }
    }

    private class CtorArgWalker : CSharpSyntaxWalker
    {
        private readonly AssignedValueWalker inner;

        internal CtorArgWalker(AssignedValueWalker inner)
        {
            this.inner = inner;
        }

        public override void VisitConstructorDeclaration(ConstructorDeclarationSyntax node)
        {
            if (node.Initializer is { } initializer &&
                inner.semanticModel.TryGetSymbol(initializer, inner.cancellationToken, out var chained) &&
                TypeSymbolComparer.Equal(chained.ContainingType, inner.CurrentSymbol.ContainingType))
            {
                inner.HandleInvoke(chained, node.Initializer.ArgumentList);
            }
        }

        public override void VisitObjectCreationExpression(ObjectCreationExpressionSyntax node)
        {
            if (inner.semanticModel.TryGetSymbol(node, inner.cancellationToken, out var ctor) &&
                TypeSymbolComparer.Equal(ctor.ContainingType, inner.CurrentSymbol.ContainingType))
            {
                inner.HandleInvoke(ctor, node.ArgumentList);
            }
        }
    }

    private class MemberWalkers
    {
        private readonly Dictionary<SyntaxNode, AssignedValueWalker> map = new();

        internal MemberWalkers? Parent { get; set; }

        private Dictionary<SyntaxNode, AssignedValueWalker> Map => Parent?.Map ??
                                                                   map;

        internal void Add(SyntaxNode location, AssignedValueWalker walker)
        {
            Map.Add(location, walker);
        }

        internal bool TryGetValue(SyntaxNode location, [NotNullWhen(true)] out AssignedValueWalker? walker)
        {
            return Map.TryGetValue(location, out walker);
        }

        internal void Clear()
        {
            foreach (var walker in map.Values)
            {
                ((IDisposable)walker)?.Dispose();
            }

            map.Clear();
            Parent = null;
        }
    }
}
