using DataOrganizer.Security.Helpers;
using DataOrganizer.Shared.Constants;
using DataOrganizer.TestSupport.Common;
using System;

namespace DataOrganizer.Security.UnitTests.TestHelpers.Factories;

/// <summary>
/// Builds pinned secrets for the tests.
/// </summary>
internal static class SecretFactory
{
	#region Methods
	/// <summary>
	/// A pinned buffer holding a copy of the given bytes.
	/// </summary>
	public static PinnedBuffer CreateBuffer(ReadOnlySpan<byte> value)
	{
		PinnedBuffer buffer = new(value.Length);

		value.CopyTo(buffer.AsSpan());

		return buffer;
	}

	/// <summary>
	/// A pinned buffer holding the UTF-8 bytes of the given password.
	/// </summary>
	public static PinnedBuffer CreatePassword(string value) => CreateBuffer(TextDefaults.Encoding.GetBytes(value));

	/// <summary>
	/// A pinned buffer holding random key material of the given size.
	/// </summary>
	public static PinnedBuffer CreateRandomKey(int size = 32) => CreateBuffer(RandomValues.CreateBytes(size));

	/// <summary>
	/// A secret holding a random string of the given length.
	/// </summary>
	public static PinnedSecret CreateRandomSecret(int length = 10) => CreateSecret(RandomString.Create(length));

	/// <summary>
	/// A secret holding the given characters.
	/// </summary>
	public static PinnedSecret CreateSecret(string value)
	{
		PinnedSecret secret = new(value.Length);

		value
			.AsSpan()
			.CopyTo(secret.AsSpan());

		return secret;
	}
	#endregion
}
