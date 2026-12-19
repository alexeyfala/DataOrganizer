using DataOrganizer.Security.Helpers;

namespace DataOrganizer.Security.UnitTests.TestHelpers.Factories;

/// <summary>
/// Builds key derivation costs for the tests. A test that derives a key from a password registers one
/// of them; without it the single derivation costs about half a second.
/// </summary>
internal static class Argon2SettingsFactory
{
	#region Methods
	/// <summary>
	/// The lowest supported cost: a test whose subject is not the cost pays milliseconds
	/// instead of the memory a shipped blob is written with.
	/// </summary>
	public static Argon2Settings CreateLowestCost() => new()
	{
		DegreeOfParallelism = 1,
		MemorySize = 8192,
		NumberOfPasses = 1
	};

	/// <summary>
	/// A cost other than the lowest one and as cheap: what a blob written before a change
	/// of the cost carries.
	/// </summary>
	public static Argon2Settings CreateOutdatedCost() => new()
	{
		DegreeOfParallelism = 1,
		MemorySize = 16384,
		NumberOfPasses = 1
	};
	#endregion
}
