using Microsoft.CodeAnalysis;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Tells how types derive from one another.
/// </summary>
internal static class TypeHierarchy
{
	#region Methods
	/// <summary>
	/// Tells whether a type is another type or derives from it, generic types compared by their definitions.
	/// </summary>
	public static bool DerivesFrom(INamedTypeSymbol type, INamedTypeSymbol baseType)
	{
		for (INamedTypeSymbol? current = type; current is not null; current = current.BaseType)
		{
			if (SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, baseType.OriginalDefinition))
			{
				return true;
			}
		}

		return false;
	}
	#endregion
}
