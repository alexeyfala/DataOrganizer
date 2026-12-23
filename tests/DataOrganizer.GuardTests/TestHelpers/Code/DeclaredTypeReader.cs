using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Reads the types that the code of a compilation declares.
/// </summary>
internal static class DeclaredTypeReader
{
	#region Methods
	/// <summary>
	/// Finds the types declared in the files under the path, nested ones and delegates included and a partial one once;
	/// every file by default.
	/// </summary>
	public static IEnumerable<INamedTypeSymbol> FindTypes(Compilation compilation, string pathPrefix = "")
	{
		return compilation
			.SyntaxTrees
			.Where(x => x.FilePath.StartsWith(pathPrefix, StringComparison.Ordinal))
			.SelectMany(tree => EnumerateDeclaredTypes(compilation.GetSemanticModel(tree)))
			.Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Enumerates the types that the tree of a semantic model declares, nested ones and delegates included.
	/// </summary>
	private static IEnumerable<INamedTypeSymbol> EnumerateDeclaredTypes(SemanticModel model)
	{
		return model
			.SyntaxTree
			.GetRoot()
			.DescendantNodes()
			.Where(static x => x is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax)
			.Select(x => model.GetDeclaredSymbol(x))
			.OfType<INamedTypeSymbol>();
	}
	#endregion
}
