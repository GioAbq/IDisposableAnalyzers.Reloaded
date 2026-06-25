namespace IDisposableAnalyzers;

using System.Collections.Generic;
using System.Threading;
using Gu.Roslyn.AnalyzerExtensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal sealed class ConstructorsWalker : PooledWalker<ConstructorsWalker>
{
    private readonly List<ConstructorDeclarationSyntax> nonPrivateCtors = new();
    private readonly List<ObjectCreationExpressionSyntax> objectCreations = new();
    private readonly List<ConstructorInitializerSyntax> initializers = new();

    private SemanticModel semanticModel = null!;
    private CancellationToken cancellationToken;
    private TypeDeclarationSyntax context = null!;
    private INamedTypeSymbol? type;

    private ConstructorsWalker()
    {
    }

    internal IReadOnlyList<ConstructorDeclarationSyntax> NonPrivateCtors => nonPrivateCtors;

    internal IReadOnlyList<ObjectCreationExpressionSyntax> ObjectCreations => objectCreations;

    internal IReadOnlyList<ConstructorInitializerSyntax> Initializers => initializers;

    internal ConstructorDeclarationSyntax? Default { get; private set; }

    private INamedTypeSymbol Type => type ??= (INamedTypeSymbol)semanticModel.GetDeclaredSymbolSafe(context, cancellationToken)!;

    public override void VisitConstructorDeclaration(ConstructorDeclarationSyntax node)
    {
        if (ReferenceEquals(context, node.Parent))
        {
            if (!node.Modifiers.Any(SyntaxKind.PrivateKeyword))
            {
                nonPrivateCtors.Add(node);
            }

            if (node.ParameterList.Parameters.Count == 0)
            {
                Default = node;
            }
        }

        base.VisitConstructorDeclaration(node);
    }

    public override void VisitObjectCreationExpression(ObjectCreationExpressionSyntax node)
    {
        if (node.Type is SimpleNameSyntax typeName &&
            typeName.Identifier.ValueText == context.Identifier.ValueText)
        {
            if (semanticModel.TryGetSymbol(node, cancellationToken, out var ctor) &&
                TypeSymbolComparer.Equal(Type, ctor.ContainingType))
            {
                objectCreations.Add(node);
            }
        }
        else if (node.Type is QualifiedNameSyntax qualifiedName &&
                 qualifiedName.Right.Identifier.ValueText == context.Identifier.ValueText)
        {
            if (semanticModel.TryGetSymbol(node, cancellationToken, out var ctor) &&
                TypeSymbolComparer.Equal(Type, ctor.ContainingType))
            {
                objectCreations.Add(node);
            }
        }
        else if (semanticModel.TryGetSymbol(node, cancellationToken, out var ctor) &&
                 TypeSymbolComparer.Equal(Type, ctor.ContainingType))
        {
            objectCreations.Add(node);
        }

        base.VisitObjectCreationExpression(node);
    }

    public override void VisitConstructorInitializer(ConstructorInitializerSyntax node)
    {
        if (node.Parent?.Parent == context)
        {
            initializers.Add(node);
        }

        base.VisitConstructorInitializer(node);
    }

    internal static ConstructorsWalker Borrow(TypeDeclarationSyntax context, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        var walker = Borrow(() => new ConstructorsWalker());
        walker.semanticModel = semanticModel;
        walker.cancellationToken = cancellationToken;
        walker.context = context;

        if (context.Modifiers.Any(SyntaxKind.PartialKeyword))
        {
            foreach (var reference in walker.Type.DeclaringSyntaxReferences)
            {
                walker.Visit(reference.GetSyntax(cancellationToken));
            }
        }
        else
        {
            walker.Visit(context);
            if (context is StructDeclarationSyntax)
            {
                return walker;
            }

            if (context is ClassDeclarationSyntax { BaseList: null })
            {
                return walker;
            }
        }

        if (walker.nonPrivateCtors.Count == 0 &&
            walker.Default is null)
        {
            if (Constructor.TryFindDefault(walker.Type, Search.Recursive, out var defaultCtor) &&
                defaultCtor.TrySingleDeclaration(cancellationToken, out ConstructorDeclarationSyntax? defaultCtorDeclaration))
            {
                walker.Default = defaultCtorDeclaration;
                if (!defaultCtorDeclaration.Modifiers.Any(SyntaxKind.PrivateKeyword))
                {
                    walker.nonPrivateCtors.Add(defaultCtorDeclaration);
                }

                walker.Visit(walker.Default);
            }
        }

        return walker;
    }

    protected override void Clear()
    {
        nonPrivateCtors.Clear();
        objectCreations.Clear();
        initializers.Clear();
        Default = null!;
        semanticModel = null!;
        cancellationToken = CancellationToken.None;
        type = null!;
        context = null!;
    }
}
