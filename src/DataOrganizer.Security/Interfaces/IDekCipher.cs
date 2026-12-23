using DataOrganizer.Database.Repository.Dto;
using DataOrganizer.Security.Helpers;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;

namespace DataOrganizer.Security.Interfaces;

/// <summary>
/// Encrypts and decrypts contents with a data encryption key.
/// </summary>
internal interface IDekCipher : IDekDecryptor
{
	#region Methods
	/// <summary>
	/// Decrypts a sequence of contents using a DEK directly; every item is bound to the contents purpose.
	/// </summary>
	IEnumerable<ValidatedContents> DecryptContents(ValidatedContents[] contents, PinnedBuffer dek);

	/// <summary>
	/// Encrypts a sequence of contents using a DEK directly; every item is bound to the contents purpose.
	/// </summary>
	IEnumerable<ValidatedContents> EncryptContents(ValidatedContents[] contents, PinnedBuffer dek);

	/// <summary>
	/// Encrypts data using a DEK directly (no KDF). For content encryption.
	/// </summary>
	/// <exception cref="CryptographicException">The key material is unusable or the operation failed.</exception>
	/// <exception cref="ArgumentNullException">The input or the key is absent.</exception>
	byte[] EncryptWithDek(
		byte[] input,
		PinnedBuffer dek,
		ContentIdentity identity);
	#endregion
}
