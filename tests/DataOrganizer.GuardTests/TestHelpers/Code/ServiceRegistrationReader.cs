using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Reads the calls of methods on a service collection and the classes they register.
/// </summary>
internal static class ServiceRegistrationReader
{
	#region Data
	/// <summary>
	/// Metadata name of the service collection of the dependency injection of .NET.
	/// </summary>
	private const string ServiceCollectionName = "Microsoft.Extensions.DependencyInjection.IServiceCollection";
	#endregion

	#region Methods
	/// <summary>
	/// Finds the calls of methods on a service collection in the files under the path, every file by default; none when
	/// the compilation does not know the service collection.
	/// </summary>
	public static IEnumerable<ServiceRegistration> FindRegistrations(Compilation compilation, string pathPrefix = "")
	{
		INamedTypeSymbol? collection = compilation.GetTypeByMetadataName(ServiceCollectionName);

		return compilation
			.SyntaxTrees
			.Where(x => x.FilePath.StartsWith(pathPrefix, StringComparison.Ordinal))
			.SelectMany(tree => EnumerateRegistrations(compilation.GetSemanticModel(tree), collection));
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Enumerates the classes declared in the compilation among the types of the values a call registers, each once as
	/// declared.
	/// </summary>
	private static IEnumerable<INamedTypeSymbol> EnumerateClasses(SemanticModel model, InvocationExpressionSyntax call)
	{
		IEnumerable<ITypeSymbol> typeArguments = model.GetSymbolInfo(call).Symbol is IMethodSymbol method
			? method.TypeArguments
			: [];

		return typeArguments
			.Concat(call.ArgumentList.Arguments.SelectMany(x => EnumerateValueTypes(model, x.Expression)))
			.OfType<INamedTypeSymbol>()
			.Where(static x => x.TypeKind == TypeKind.Class && x.Locations.Any(static location => location.IsInSource))
			.Select(static x => x.OriginalDefinition)
			.Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default);
	}

	/// <summary>
	/// Enumerates the calls in the tree of a semantic model that are made on the service collection.
	/// </summary>
	private static IEnumerable<ServiceRegistration> EnumerateRegistrations(SemanticModel model, INamedTypeSymbol? collection)
	{
		return model
			.SyntaxTree
			.GetRoot()
			.DescendantNodes()
			.OfType<InvocationExpressionSyntax>()
			.Where(x => IsMadeOnCollection(
				model,
				x,
				collection))
			.Select(x => new ServiceRegistration
			{
				Classes = [.. EnumerateClasses(model, x)],
				Holder = EnclosingTypeReader.Find(model, x),
				Location = x.GetLocation()
			});
	}

	/// <summary>
	/// Enumerates the types of the values that the return statements of a block give, the code of nested functions left
	/// out.
	/// </summary>
	private static IEnumerable<ITypeSymbol?> EnumerateReturnedTypes(SemanticModel model, BlockSyntax block)
	{
		return block
			.DescendantNodes(static x => x is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax))
			.OfType<ReturnStatementSyntax>()
			.Select(x => x.Expression is { } value ? model.GetTypeInfo(value).Type : null);
	}

	/// <summary>
	/// Enumerates the types of the values an argument gives: what a factory returns, what a method given by its name
	/// returns, the value of any other expression.
	/// </summary>
	private static IEnumerable<ITypeSymbol?> EnumerateValueTypes(SemanticModel model, ExpressionSyntax argument)
	{
		return argument switch
		{
			AnonymousFunctionExpressionSyntax { ExpressionBody: { } body } => [model.GetTypeInfo(body).Type],
			AnonymousFunctionExpressionSyntax { Block: { } block } => EnumerateReturnedTypes(model, block),
			_ => [model.GetTypeInfo(argument).Type ?? (model.GetSymbolInfo(argument).Symbol as IMethodSymbol)?.ReturnType]
		};
	}

	/// <summary>
	/// Tells whether a call is made on the service collection or on a type that implements it.
	/// </summary>
	private static bool IsMadeOnCollection(
		SemanticModel model,
		InvocationExpressionSyntax call,
		INamedTypeSymbol? collection)
	{
		if (call.Expression is not MemberAccessExpressionSyntax access
			|| model.GetTypeInfo(access.Expression).Type is not { } type)
		{
			return false;
		}

		return SymbolEqualityComparer
			.Default
			.Equals(type, collection)
			|| type.AllInterfaces.Any(x => SymbolEqualityComparer.Default.Equals(x, collection));
	}
	#endregion
}
