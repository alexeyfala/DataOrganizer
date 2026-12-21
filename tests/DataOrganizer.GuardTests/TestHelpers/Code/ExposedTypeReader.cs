using Microsoft.CodeAnalysis;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Reads the types that the visible part of a type names, which must be as visible as the type: C# refuses a public
/// member whose signature names an internal type.
/// </summary>
internal static class ExposedTypeReader
{
	#region Methods
	/// <summary>
	/// Finds the other types that the base class of a type, the base interfaces of an interface, the constraints of its
	/// type parameters and the signatures of its public and protected members name, its nested types of that access
	/// included; each once as its outermost type, a generic one as its definition.
	/// </summary>
	public static IEnumerable<INamedTypeSymbol> FindTypes(INamedTypeSymbol type)
	{
		return EnumerateNamed(type)
			.SelectMany(EnumerateParts)
			.Select(EnclosingTypeReader.FindOutermost)
			.Where(x => !SymbolEqualityComparer.Default.Equals(x, type.OriginalDefinition))
			.Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Enumerates the types the signature of a member names; none for a member of another kind.
	/// </summary>
	private static IEnumerable<ITypeSymbol> EnumerateMemberTypes(ISymbol member)
	{
		return member switch
		{
			IFieldSymbol field => [field.Type],
			IPropertySymbol property => [property.Type, .. property.Parameters.Select(static x => x.Type)],
			IEventSymbol @event => [@event.Type],
			IMethodSymbol method =>
			[
				method.ReturnType,
				.. method.Parameters.Select(static x => x.Type),
				.. method.TypeParameters.SelectMany(static x => x.ConstraintTypes)
			],
			INamedTypeSymbol nested => EnumerateNamed(nested),
			_ => []
		};
	}

	/// <summary>
	/// Enumerates the types the visible part of a type names as written, with their type arguments still in them.
	/// </summary>
	private static IEnumerable<ITypeSymbol> EnumerateNamed(INamedTypeSymbol type)
	{
		IEnumerable<ITypeSymbol> bases = type.TypeKind == TypeKind.Interface
			? type.Interfaces
			: type.BaseType is { } baseType ? [baseType] : [];

		return bases
			.Concat(type.TypeParameters.SelectMany(static x => x.ConstraintTypes))
			.Concat(type
				.GetMembers()
				.Where(IsVisible)
				.SelectMany(EnumerateMemberTypes));
	}

	/// <summary>
	/// Enumerates the named types a type is made of: the type itself and its type arguments, the element of an array and
	/// the target of a pointer, nested ones included.
	/// </summary>
	private static IEnumerable<INamedTypeSymbol> EnumerateParts(ITypeSymbol type)
	{
		return type switch
		{
			INamedTypeSymbol named => [named, .. named.TypeArguments.SelectMany(EnumerateParts)],
			IArrayTypeSymbol array => EnumerateParts(array.ElementType),
			IPointerTypeSymbol pointer => EnumerateParts(pointer.PointedAtType),
			_ => []
		};
	}

	/// <summary>
	/// Tells whether a member is visible outside its assembly: public, protected, or protected internal.
	/// </summary>
	private static bool IsVisible(ISymbol member)
	{
		return member.DeclaredAccessibility is Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal;
	}
	#endregion
}
