using Microsoft.CodeAnalysis;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Tells the members and the types that a program outside the code finds and calls.
/// </summary>
internal static class OutsideCallers
{
	#region Data
	/// <summary>
	/// Name of the interface of the factory of a database context that the tools of Entity Framework find and call.
	/// </summary>
	private const string DesignTimeFactoryName = "IDesignTimeDbContextFactory";

	/// <summary>
	/// Name of the method the runtime starts a program with.
	/// </summary>
	private const string EntryPointName = "Main";
	#endregion

	#region Methods
	/// <summary>
	/// Tells whether the runtime or the installer calls a method.
	/// </summary>
	public static bool IsCalled(IMethodSymbol method)
	{
		return (method.IsStatic && method.Name == EntryPointName) || InstallerCustomActions.IsCustomAction(method);
	}

	/// <summary>
	/// Tells whether the runtime, the installer or the tools of Entity Framework call a type.
	/// </summary>
	public static bool IsCalled(INamedTypeSymbol type)
	{
		return type
			.GetMembers()
			.OfType<IMethodSymbol>()
			.Any(IsCalled)
			|| type.Interfaces.Any(static x => x.Name == DesignTimeFactoryName);
	}
	#endregion
}
