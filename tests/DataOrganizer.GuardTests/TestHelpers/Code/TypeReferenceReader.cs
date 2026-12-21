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
	/// Finds the types that the files under the path name or reach, every file by default, each once as its outermost
	/// type and a generic one as its definition.
	/// </summary>
	public static IEnumerable<INamedTypeSymbol> FindTypes(Compilation compilation, string pathPrefix = "")
	{
		return compilation
			.SyntaxTrees
			.Where(x => x.FilePath.StartsWith(pathPrefix, StringComparison.Ordinal))
			.SelectMany(tree => EnumerateTypes(compilation.GetSemanticModel(tree)))
			.Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Enumerates the types that the names of the tree of a semantic model bind to: a type itself, the type of a member;
	/// a name the compilation binds to several candidates gives the type of each.
	/// </summary>
	private static IEnumerable<INamedTypeSymbol> EnumerateTypes(SemanticModel model)
	{
		return model
			.SyntaxTree
			.GetRoot()
			.DescendantNodes()
			.OfType<SimpleNameSyntax>()
			.Select(x => model.GetSymbolInfo(x))
			.SelectMany(static x => x.Symbol is { } symbol ? [symbol] : x.CandidateSymbols)
			.Select(GetOwner)
			.OfType<INamedTypeSymbol>()
			.Select(EnclosingTypeReader.FindOutermost);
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
