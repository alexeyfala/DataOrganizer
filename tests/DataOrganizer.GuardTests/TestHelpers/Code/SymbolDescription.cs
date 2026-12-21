using Microsoft.CodeAnalysis;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Describes a member or a type that a guard reports.
/// </summary>
internal static class SymbolDescription
{
	#region Methods
	/// <summary>
	/// Describes a member or a type by the file and the line of its declaration, the type that holds it and a name: its
	/// own when none is given.
	/// </summary>
	public static string Describe(ISymbol symbol, string? name = null)
	{
		FileLinePositionSpan span = symbol.Locations[0].GetLineSpan();

		string owner = symbol.ContainingType is { } type ? $"{type.Name}." : string.Empty;

		return $"{span.Path}:{span.StartLinePosition.Line + 1} {owner}{name ?? symbol.Name}";
	}
	#endregion
}
