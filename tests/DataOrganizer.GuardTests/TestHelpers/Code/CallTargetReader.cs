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
	/// Finds the members whose calls run a method, each once as declared, the method first: the members it overrides and
	/// the interface members that it or a member it overrides implements for the given types.
	/// </summary>
	public static IEnumerable<IMethodSymbol> FindTargets(IMethodSymbol method, IReadOnlyCollection<INamedTypeSymbol> types)
	{
		IMethodSymbol[] overridden = [.. EnumerateOverridden(method)];

		return overridden
			.Concat(overridden.SelectMany(x => InterfaceMembers.FindImplemented(x, types)).OfType<IMethodSymbol>())
			.Distinct<IMethodSymbol>(SymbolEqualityComparer.Default);
	}

	/// <summary>
	/// Tells whether one of the called methods, given by their documentation comment ids, runs a method.
	/// </summary>
	public static bool IsCalled(
		IMethodSymbol method,
		IReadOnlyCollection<INamedTypeSymbol> types,
		IReadOnlySet<string> calledIds)
	{
		return FindTargets(method, types).Any(x => calledIds.Contains(x.GetDocumentationCommentId()!));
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
	/// Enumerates a method and the methods it overrides, as declared.
	/// </summary>
	private static IEnumerable<IMethodSymbol> EnumerateOverridden(IMethodSymbol method)
	{
		for (IMethodSymbol? current = method; current is not null; current = current.OverriddenMethod)
		{
			yield return current.OriginalDefinition;
		}
	}
	#endregion
}
