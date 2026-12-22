using DataOrganizer.Security.Helpers;
using System;
using System.Security.Cryptography;

namespace DataOrganizer.Security.Interfaces;

/// <summary>
/// Brings the password wrapper of a data encryption key to the current derivation cost.
/// </summary>
internal interface IDekWrapperUpdater
{
	#region Methods
	/// <summary>
	/// Wraps the DEK with the password again when the wrapper records a derivation cost other than
	/// the current one; <c>null</c> when the recorded cost is current or cannot be read.
	/// </summary>
	/// <exception cref="CryptographicException">The key material is unusable or the operation failed.</exception>
	/// <exception cref="ArgumentNullException">The wrapper, the key or the password is absent.</exception>
	byte[]? RewrapIfOutdated(
		byte[] wrapped,
		PinnedBuffer dek,
		PinnedBuffer password,
		ContentIdentity identity);
	#endregion
}
