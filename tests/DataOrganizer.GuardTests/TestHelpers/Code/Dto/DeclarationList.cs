using Microsoft.CodeAnalysis;
using System.Collections.Generic;

namespace DataOrganizer.GuardTests.TestHelpers.Code.Dto;

/// <summary>
/// A list of a declaration, as the parameters of a method or the base types of a type.
/// </summary>
internal sealed record DeclarationList
{
	#region Properties
	/// <summary>
	/// The last token of the list: its closing parenthesis, or the end of the last item of a list without one.
	/// </summary>
	public required SyntaxToken Closing { get; init; }

	/// <summary>
	/// The items in their order.
	/// </summary>
	public required IReadOnlyList<SyntaxNode> Items { get; init; }

	/// <summary>
	/// The token the first item follows, as an opening parenthesis or a colon.
	/// </summary>
	public required SyntaxToken Opening { get; init; }
	#endregion
}
