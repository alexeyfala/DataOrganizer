using Microsoft.CodeAnalysis;

namespace DataOrganizer.GuardTests.TestHelpers.Code.Dto;

/// <summary>
/// A call on a messenger that sends a message, registers a recipient or unregisters one.
/// </summary>
internal sealed record MessengerCall
{
	#region Properties
	/// <summary>
	/// Place of the call in the code.
	/// </summary>
	public required Location Location { get; init; }

	/// <summary>
	/// Type of the message; <see langword="null" /> for a call that covers every message its recipient receives.
	/// </summary>
	public required ITypeSymbol? Message { get; init; }

	/// <summary>
	/// Type of the recipient as the call sees it; <see langword="null" /> for a call that sends a message.
	/// </summary>
	public required ITypeSymbol? Recipient { get; init; }
	#endregion
}
