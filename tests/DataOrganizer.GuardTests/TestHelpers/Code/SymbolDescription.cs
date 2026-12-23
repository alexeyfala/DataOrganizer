using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using Microsoft.CodeAnalysis;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Describes a member, a type or a place of the code that a guard reports.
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
		string owner = symbol.ContainingType is { } type ? $"{type.Name}." : string.Empty;

		return Describe(symbol.Locations[0], $"{owner}{name ?? symbol.Name}");
	}

	/// <summary>
	/// Describes a place of the code by its file and its line, followed by a text.
	/// </summary>
	public static string Describe(Location location, string text)
	{
		FileLinePositionSpan span = location.GetLineSpan();

		return $"{span.Path}:{span.StartLinePosition.Line + 1} {text}";
	}

	/// <summary>
	/// Describes the second of two neighbours by its place, its text and the text of the first.
	/// </summary>
	public static string Describe(SyntaxNeighbours neighbours)
	{
		return Describe(neighbours.Next.GetLocation(), $"{neighbours.Next} stands below {neighbours.Previous}");
	}
	#endregion
}
