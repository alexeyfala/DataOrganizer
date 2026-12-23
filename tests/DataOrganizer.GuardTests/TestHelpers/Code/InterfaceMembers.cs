using Microsoft.CodeAnalysis;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Tells the members of types that implement members of interfaces.
/// </summary>
internal static class InterfaceMembers
{
	#region Methods
	/// <summary>
	/// Finds the interface members that a member implements for the given types that are or derive from its type, each as
	/// declared; one that it implements for several types comes for each.
	/// </summary>
	public static IEnumerable<ISymbol> FindImplemented(ISymbol member, IReadOnlyCollection<INamedTypeSymbol> types)
	{
		// The name of an explicit implementation starts with the name of its interface.
		string name = member.Name[(member.Name.LastIndexOf('.', StringComparison.Ordinal) + 1)..];

		return types
			.Where(x => TypeHierarchy.DerivesFrom(x, member.ContainingType))
			.SelectMany(type => type
				.AllInterfaces
				.SelectMany(x => x.GetMembers(name))
				.Where(x => SymbolEqualityComparer.Default.Equals(
					type.FindImplementationForInterfaceMember(x)?.OriginalDefinition,
					member.OriginalDefinition)))
			.Select(static x => x.OriginalDefinition);
	}

	/// <summary>
	/// Tells whether a property implements the <c>set</c> of an interface for its type or for one of the given types that
	/// derive from it: the code may write it through the interface, and C# takes no <c>init</c> for it.
	/// </summary>
	public static bool ImplementsSetter(IPropertySymbol property, IReadOnlyCollection<INamedTypeSymbol> types)
	{
		return FindImplemented(property, types)
			.OfType<IPropertySymbol>()
			.Any(static x => x.SetMethod is { IsInitOnly: false });
	}

	/// <summary>
	/// Tells whether a member implements a member of an interface for its type or for one of the given types that derive
	/// from it: the code may reach it through the interface, and C# keeps it public.
	/// </summary>
	public static bool IsImplementation(ISymbol member, IReadOnlyCollection<INamedTypeSymbol> types) => FindImplemented(member, types).Any();
	#endregion
}
