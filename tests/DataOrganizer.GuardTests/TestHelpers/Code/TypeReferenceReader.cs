using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Reads the types that code names or reaches through their members: a type name, a member, an extension method, a
/// constant, a <c>nameof</c>; a documentation comment names no type.
/// </summary>
internal static class TypeReferenceReader
{
	#region Methods
	/// <summary>
	/// Finds the places in the files under the path that name or reach a type, every file by default, a generic type as
	/// its definition.
	/// </summary>
	public static IEnumerable<SourceTypeReference> FindReferences(Compilation compilation, string pathPrefix = "")
	{
		return EnumerateModels(compilation, pathPrefix).SelectMany(static model => EnumerateNames(model)
			.SelectMany(name => EnumerateTypes(model, name)
				.Select(type => new SourceTypeReference
				{
					IsBase = name.Parent is BaseTypeSyntax or QualifiedNameSyntax { Parent: BaseTypeSyntax },
					Referrer = EnclosingTypeReader.Find(model, name),
					Type = type.OriginalDefinition
				})));
	}

	/// <summary>
	/// Finds the types that the files under the path name or reach, every file by default, each once as its outermost
	/// type and a generic one as its definition.
	/// </summary>
	public static IEnumerable<INamedTypeSymbol> FindTypes(Compilation compilation, string pathPrefix = "")
	{
		return EnumerateModels(compilation, pathPrefix)
			.SelectMany(static model => EnumerateNames(model).SelectMany(name => EnumerateTypes(model, name)))
			.Select(EnclosingTypeReader.FindOutermost)
			.Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Enumerates the semantic models of the files under the path.
	/// </summary>
	private static IEnumerable<SemanticModel> EnumerateModels(Compilation compilation, string pathPrefix)
	{
		return compilation
			.SyntaxTrees
			.Where(x => x.FilePath.StartsWith(pathPrefix, StringComparison.Ordinal))
			.Select(x => compilation.GetSemanticModel(x));
	}

	/// <summary>
	/// Enumerates the names in the tree of a semantic model.
	/// </summary>
	private static IEnumerable<SimpleNameSyntax> EnumerateNames(SemanticModel model)
	{
		return model
			.SyntaxTree
			.GetRoot()
			.DescendantNodes()
			.OfType<SimpleNameSyntax>();
	}

	/// <summary>
	/// Enumerates the types that a name binds to: a type itself, the type of a member; a name the compilation binds to
	/// several candidates gives the type of each.
	/// </summary>
	private static IEnumerable<INamedTypeSymbol> EnumerateTypes(SemanticModel model, SimpleNameSyntax name)
	{
		SymbolInfo info = model.GetSymbolInfo(name);

		return (info.Symbol is { } symbol ? [symbol] : info.CandidateSymbols)
			.Select(GetOwner)
			.OfType<INamedTypeSymbol>();
	}

	/// <summary>
	/// Gets the type a symbol stands for: a type itself, the type of a member; <see langword="null" /> for a local, a
	/// parameter, a namespace and the like.
	/// </summary>
	private static INamedTypeSymbol? GetOwner(ISymbol symbol)
	{
		return symbol switch
		{
			INamedTypeSymbol type => type,
			IMethodSymbol or IPropertySymbol or IFieldSymbol or IEventSymbol => symbol.ContainingType,
			_ => null
		};
	}
	#endregion
}
