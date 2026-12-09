using System.Security.Cryptography;

namespace DataOrganizer.TestSupport.Common;

/// <summary>
/// Source of random strings.
/// </summary>
public static class RandomString
{
	#region Methods
	/// <summary>
	/// Generates a random string in upper case of the required length.
	/// </summary>
	public static string Create(int length)
	{
		const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

		return RandomNumberGenerator.GetString(alphabet, length);
	}
	#endregion
}
