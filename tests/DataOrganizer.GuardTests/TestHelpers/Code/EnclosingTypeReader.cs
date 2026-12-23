using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Finds the types around a node of code or around a type.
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

	/// <summary>
	/// Finds the outermost type around a type, the type itself when it is not nested, as declared.
	/// </summary>
	public static INamedTypeSymbol FindOutermost(INamedTypeSymbol type)
	{
		INamedTypeSymbol current = type.OriginalDefinition;

		while (current.ContainingType is { } outer)
		{
			current = outer.OriginalDefinition;
		}

		return current;
	}

	/// <summary>
	/// Tells whether a type is the owner or a type nested in it, generic types compared by their definitions;
	/// <see langword="null" />, code outside a type, lies outside it.
	/// </summary>
	public static bool IsInside(INamedTypeSymbol? type, INamedTypeSymbol owner)
	{
		for (INamedTypeSymbol? current = type; current is not null; current = current.ContainingType)
		{
			if (SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, owner.OriginalDefinition))
			{
				return true;
			}
		}

		return false;
	}
	#endregion
}
