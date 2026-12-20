using Microsoft.CodeAnalysis;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Describes a member that a guard reports.
/// </summary>
internal static class SymbolDescription
{
	#region Methods
	/// <summary>
	/// Describes a member by the file and the line of its declaration, its type and a name: its own when none is given.
	/// </summary>
	public static string Describe(ISymbol member, string? name = null)
	{
		FileLinePositionSpan span = member.Locations[0].GetLineSpan();

		return $"{span.Path}:{span.StartLinePosition.Line + 1} {member.ContainingType.Name}.{name ?? member.Name}";
	}
	#endregion
}
