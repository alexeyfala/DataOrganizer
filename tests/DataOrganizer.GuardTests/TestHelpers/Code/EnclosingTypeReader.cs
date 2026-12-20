using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Finds the type whose code holds a node.
/// </summary>
internal static class EnclosingTypeReader
{
	#region Methods
	/// <summary>
	/// Finds the innermost type declared around a node; <see langword="null" /> for code outside a type.
	/// </summary>
	public static INamedTypeSymbol? Find(SemanticModel model, SyntaxNode node)
	{
		return node.FirstAncestorOrSelf<BaseTypeDeclarationSyntax>() is { } type
			? model.GetDeclaredSymbol(type)
			: null;
	}
	#endregion
}
