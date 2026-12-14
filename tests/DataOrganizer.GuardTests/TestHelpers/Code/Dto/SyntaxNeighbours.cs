using Microsoft.CodeAnalysis;

namespace DataOrganizer.GuardTests.TestHelpers.Code.Dto;

/// <summary>
/// Two neighbouring nodes of one list of a syntax tree, as two members of a type or two statements of a block.
/// </summary>
internal sealed record SyntaxNeighbours
{
	#region Properties
	/// <summary>
	/// The second node of the pair.
	/// </summary>
	public required SyntaxNode Next { get; init; }

	/// <summary>
	/// The first node of the pair.
	/// </summary>
	public required SyntaxNode Previous { get; init; }
	#endregion
}
