using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Reads the members of declared types that code names or calls without naming them; a documentation comment names
/// none.
/// </summary>
internal static class MemberReferenceReader
{
	#region Methods
	/// <summary>
	/// Finds the members of declared types that the files under the path name or reach, every file by default, each once
	/// as declared.
	/// </summary>
	public static IEnumerable<ISymbol> FindMembers(Compilation compilation, string pathPrefix = "")
	{
		return compilation
			.SyntaxTrees
			.Where(x => x.FilePath.StartsWith(pathPrefix, StringComparison.Ordinal))
			.SelectMany(tree => EnumerateMembers(compilation.GetSemanticModel(tree)))
			.Select(GetDeclaration)
			.Where(static x => x is IMethodSymbol or IPropertySymbol or IFieldSymbol or IEventSymbol
				&& x.Locations.Any(static location => location.IsInSource))
			.OfType<ISymbol>()
			.Distinct(SymbolEqualityComparer.Default);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Tells whether a constructor calls the parameterless constructor of the base class without naming it.
	/// </summary>
	private static bool CallsBaseImplicitly(IMethodSymbol constructor)
	{
		return constructor.IsImplicitlyDeclared
			|| constructor.DeclaringSyntaxReferences.Any(static x => x.GetSyntax() switch
			{
				ConstructorDeclarationSyntax declaration => declaration.Initializer is null,
				TypeDeclarationSyntax declaration => declaration.BaseList?.Types.FirstOrDefault() is not PrimaryConstructorBaseTypeSyntax,
				_ => false
			});
	}

	/// <summary>
	/// Enumerates the symbols a node binds to; a node the compilation binds to several candidates gives each.
	/// </summary>
	private static ImmutableArray<ISymbol> EnumerateBound(SemanticModel model, SyntaxNode node)
	{
		SymbolInfo info = model.GetSymbolInfo(node);

		return info.Symbol is { } symbol ? [symbol] : info.CandidateSymbols;
	}

	/// <summary>
	/// Enumerates the members an expression binds to or calls without naming them.
	/// </summary>
	private static IEnumerable<ISymbol?> EnumerateExpressionMembers(SemanticModel model, ExpressionSyntax expression)
	{
		foreach (ISymbol symbol in EnumerateBound(model, expression))
		{
			yield return symbol;
		}

		yield return model.GetConversion(expression).MethodSymbol;

		if (expression.Parent.IsKind(SyntaxKind.CollectionInitializerExpression))
		{
			yield return model.GetCollectionInitializerSymbolInfo(expression).Symbol;
		}

		if (expression is AwaitExpressionSyntax awaitExpression)
		{
			AwaitExpressionInfo info = model.GetAwaitExpressionInfo(awaitExpression);

			yield return info.GetAwaiterMethod;

			yield return info.GetResultMethod;

			yield return info.IsCompletedProperty;
		}
	}

	/// <summary>
	/// Enumerates the members of other types that a declared type uses without naming them.
	/// </summary>
	private static IEnumerable<ISymbol?> EnumerateInheritedMembers(INamedTypeSymbol? type)
	{
		if (type is null)
		{
			yield break;
		}

		foreach (ISymbol member in type.GetMembers())
		{
			yield return member switch
			{
				IMethodSymbol method => method.OverriddenMethod,
				IPropertySymbol property => property.OverriddenProperty,
				IEventSymbol @event => @event.OverriddenEvent,
				_ => null
			};
		}

		if (type is { TypeKind: TypeKind.Class, BaseType: { } baseType } && type.InstanceConstructors.Any(CallsBaseImplicitly))
		{
			yield return baseType.InstanceConstructors.FirstOrDefault(static x => x.Parameters.Length == 0);
		}
	}

	/// <summary>
	/// Enumerates the members that <c>foreach</c> calls on its collection.
	/// </summary>
	private static IEnumerable<ISymbol?> EnumerateLoopMembers(ForEachStatementInfo info)
	{
		return [info.GetEnumeratorMethod, info.MoveNextMethod, info.CurrentProperty, info.DisposeMethod];
	}

	/// <summary>
	/// Enumerates the symbols that the nodes of the tree of a semantic model bind to or reach.
	/// </summary>
	private static IEnumerable<ISymbol?> EnumerateMembers(SemanticModel model)
	{
		return model
			.SyntaxTree
			.GetRoot()
			.DescendantNodes()
			.SelectMany(x => EnumerateNodeMembers(model, x));
	}

	/// <summary>
	/// Enumerates the symbols that a node binds to or reaches.
	/// </summary>
	private static IEnumerable<ISymbol?> EnumerateNodeMembers(SemanticModel model, SyntaxNode node)
	{
		return node switch
		{
			ExpressionSyntax expression => EnumerateExpressionMembers(model, expression),
			ConstructorInitializerSyntax or AttributeSyntax or PrimaryConstructorBaseTypeSyntax => EnumerateBound(model, node),
			CommonForEachStatementSyntax loop => EnumerateLoopMembers(model.GetForEachStatementInfo(loop)),
			TypeDeclarationSyntax declaration => EnumerateInheritedMembers(model.GetDeclaredSymbol(declaration)),
			_ => []
		};
	}

	/// <summary>
	/// Gets the declared member a symbol stands for; an accessor stands for its property or event.
	/// </summary>
	private static ISymbol? GetDeclaration(ISymbol? symbol)
	{
		return symbol switch
		{
			IMethodSymbol { AssociatedSymbol: { } owner } => owner.OriginalDefinition,
			IMethodSymbol method => (method.ReducedFrom ?? method).OriginalDefinition,
			_ => symbol?.OriginalDefinition
		};
	}
	#endregion
}
