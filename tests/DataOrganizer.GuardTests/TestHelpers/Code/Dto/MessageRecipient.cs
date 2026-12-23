using Microsoft.CodeAnalysis;

namespace DataOrganizer.GuardTests.TestHelpers.Code.Dto;

/// <summary>
/// A class that receives a message of a messenger.
/// </summary>
internal sealed record MessageRecipient
{
	#region Properties
	/// <summary>
	/// Place of the class, or of the call that registers its handler of the message.
	/// </summary>
	public required Location Location { get; init; }

	/// <summary>
	/// Type of the message.
	/// </summary>
	public required ITypeSymbol Message { get; init; }

	/// <summary>
	/// The class.
	/// </summary>
	public required INamedTypeSymbol Type { get; init; }
	#endregion
}
