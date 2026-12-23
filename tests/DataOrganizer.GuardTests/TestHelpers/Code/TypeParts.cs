using Microsoft.CodeAnalysis;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Tells the types a type is made of.
/// </summary>
internal static class TypeParts
{
	#region Methods
	/// <summary>
	/// Enumerates the types a type is made of, the type itself first, nested ones included.
	/// </summary>
	public static IEnumerable<ITypeSymbol> Enumerate(ITypeSymbol type)
	{
		return type switch
		{
			INamedTypeSymbol named => [named, .. named.TypeArguments.SelectMany(Enumerate)],
			IArrayTypeSymbol array => Enumerate(array.ElementType),
			IPointerTypeSymbol pointer => Enumerate(pointer.PointedAtType),
			_ => [type]
		};
	}
	#endregion
}
