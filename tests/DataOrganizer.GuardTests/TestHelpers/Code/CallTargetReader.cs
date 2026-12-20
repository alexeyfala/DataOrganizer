using Microsoft.CodeAnalysis;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Reads the members whose calls run a method.
/// </summary>
internal static class CallTargetReader
{
	#region Methods
	/// <summary>
	/// Finds the members whose calls run a method, each as declared, the method first: the members it overrides and the
	/// interface members it implements for the given types that are or derive from its type.
	/// </summary>
	public static IEnumerable<IMethodSymbol> FindTargets(IMethodSymbol method, IReadOnlyCollection<INamedTypeSymbol> types)
	{
		HashSet<IMethodSymbol> found = [with(SymbolEqualityComparer.Default)];

		for (IMethodSymbol? current = method; current is not null; current = current.OverriddenMethod)
		{
			if (found.Add(current.OriginalDefinition))
			{
				yield return current.OriginalDefinition;
			}
		}

		IEnumerable<IMethodSymbol> implemented = types
			.Where(x => DerivesFrom(x, method.ContainingType))
			.SelectMany(type => type
				.AllInterfaces
				.SelectMany(x => x.GetMembers(method.Name).OfType<IMethodSymbol>())
				.Where(member => SymbolEqualityComparer.Default.Equals(
					type.FindImplementationForInterfaceMember(member)?.OriginalDefinition,
					method.OriginalDefinition)));

		foreach (IMethodSymbol member in implemented)
		{
			if (found.Add(member.OriginalDefinition))
			{
				yield return member.OriginalDefinition;
			}
		}
	}

	/// <summary>
	/// Tells whether a call of a member of a library may run a method: the method overrides or implements one.
	/// </summary>
	public static bool ServesLibrary(IMethodSymbol method, IReadOnlyCollection<INamedTypeSymbol> types)
	{
		return FindTargets(method, types).Any(static x => x.Locations.All(static location => location.IsInMetadata));
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Tells whether a type is another type or derives from it, generic types compared by their definitions.
	/// </summary>
	private static bool DerivesFrom(INamedTypeSymbol type, INamedTypeSymbol baseType)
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
