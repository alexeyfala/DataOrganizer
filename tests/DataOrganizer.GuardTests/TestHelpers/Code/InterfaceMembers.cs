using Microsoft.CodeAnalysis;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Tells the members of types that implement members of interfaces.
/// </summary>
internal static class InterfaceMembers
{
	#region Methods
	/// <summary>
	/// Tells whether a member implements a member of an interface of its type, which the code may reach through the
	/// interface.
	/// </summary>
	public static bool IsImplementation(ISymbol member)
	{
		return member
			.ContainingType
			.AllInterfaces
			.SelectMany(x => x.GetMembers(member.Name))
			.Any(x => SymbolEqualityComparer.Default.Equals(member.ContainingType.FindImplementationForInterfaceMember(x), member));
	}
	#endregion
}
