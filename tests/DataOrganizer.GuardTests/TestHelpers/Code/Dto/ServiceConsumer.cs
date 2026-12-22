using Microsoft.CodeAnalysis;

namespace DataOrganizer.GuardTests.TestHelpers.Code.Dto;

/// <summary>
/// A place of the code or of the markup that takes a service of the container.
/// </summary>
internal sealed record ServiceConsumer
{
	#region Properties
	/// <summary>
	/// Innermost type declared around the place; <see langword="null" /> for the markup.
	/// </summary>
	public required INamedTypeSymbol? Holder { get; init; }

	/// <summary>
	/// Tells whether the service is taken under a key.
	/// </summary>
	public required bool IsKeyed { get; init; }

	/// <summary>
	/// The key; <see langword="null" /> without a key and for a key that is no constant.
	/// </summary>
	public required object? Key { get; init; }

	/// <summary>
	/// Place in the C# code; <see langword="null" /> for the markup of the application project.
	/// </summary>
	public required Location? Location { get; init; }

	/// <summary>
	/// Type of the service, taken out of the wrapper it comes in.
	/// </summary>
	public required ITypeSymbol Service { get; init; }
	#endregion
}
