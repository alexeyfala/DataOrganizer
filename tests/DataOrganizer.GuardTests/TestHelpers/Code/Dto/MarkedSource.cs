using Microsoft.CodeAnalysis.Text;
using System.Collections.Generic;

namespace DataOrganizer.GuardTests.TestHelpers.Code.Dto;

/// <summary>
/// A sample of code with its marks taken out: its text, the places it marks and the errors it holds on purpose.
/// </summary>
internal sealed record MarkedSource
{
	#region Properties
	/// <summary>
	/// Errors the sample holds on purpose, in the order of their places.
	/// </summary>
	public required IReadOnlyList<MarkedError> Errors { get; init; }

	/// <summary>
	/// Places the sample marks, in the order of their starts.
	/// </summary>
	public required IReadOnlyList<TextSpan> Spans { get; init; }

	/// <summary>
	/// Text of the sample without its marks.
	/// </summary>
	public required string Text { get; init; }
	#endregion
}
