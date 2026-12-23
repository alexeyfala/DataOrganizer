using DataOrganizer.Security.Helpers;
using System;
using System.Security.Cryptography;

namespace DataOrganizer.Security.Interfaces;

/// <summary>
/// Decrypts contents with a data encryption key.
/// </summary>
public interface IDekDecryptor
{
	#region Methods
	/// <summary>
	/// Decrypts data using a DEK directly (no KDF). For content encryption.
	/// </summary>
	/// <exception cref="AuthenticationTagMismatchException">The key or the associated data does not fit the input, or the input has been altered.</exception>
	/// <exception cref="CryptographicException">The data is damaged, the key material is unusable, or the operation failed.</exception>
	/// <exception cref="ArgumentNullException">The input or the key is absent.</exception>
	byte[] DecryptWithDek(
		byte[] input,
		PinnedBuffer dek,
		ContentIdentity identity);
	#endregion
}
