using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Database.Entities.Extensions;
using DataOrganizer.Database.Repository.Interfaces.Database;
using DataOrganizer.Documents.FileContents.Dto;
using DataOrganizer.Documents.FileContents.Enums;
using DataOrganizer.Documents.FileContents.Interfaces;
using DataOrganizer.Documents.FileContents.Messages;
using DataOrganizer.Security.Helpers;
using DataOrganizer.Security.Interfaces;
using DataOrganizer.Shared.Extensions;
using Serilog;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Documents.FileContents.Services;

/// <inheritdoc cref="IFileContentsWriter" />
internal sealed class FileContentsWriter : IFileContentsWriter
{
	#region Data
	/// <inheritdoc cref="IContentCipher" />
	private readonly IContentCipher _contentCipher;

	/// <inheritdoc cref="IDbAccess" />
	private readonly IDbAccess _dbAccess;

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;

	/// <inheritdoc cref="IMessenger" />
	private readonly IMessenger _messenger;

	/// <inheritdoc cref="TimeProvider" />
	private readonly TimeProvider _timeProvider;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="FileContentsWriter" /> class.
	/// </summary>
	public FileContentsWriter(
		IContentCipher contentCipher,
		IDbAccess dbAccess,
		ILogger logger,
		IMessenger messenger,
		TimeProvider timeProvider)
	{
		_contentCipher = contentCipher;

		_dbAccess = dbAccess;

		_logger = logger;

		_messenger = messenger;

		_timeProvider = timeProvider;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public async Task<FileContentsWriting> WriteAsync(
		Guid fileId,
		Guid? keeperId,
		byte[] contents,
		FileContentsChange change,
		CancellationToken token = default)
	{
		if (Encrypt(keeperId, contents) is not { } output)
		{
			return new()
			{
				Status = FileContentsWriteStatus.Closed
			};
		}

		try
		{
			DateTime? updatedAt = change == FileContentsChange.Edit
				? _timeProvider.GetEntityTimestamp()
				: null;

			if (!await _dbAccess
				.UpdateFileContentsAsync(fileId, output, updatedAt, token)
				.ConfigureAwait(false))
			{
				return new()
				{
					Status = FileContentsWriteStatus.Missing
				};
			}

			_logger.LogDebug($@"Contents of file ""{fileId}"" are written in the database, {output.Length} bytes");

			if (change == FileContentsChange.Edit)
			{
				_messenger.Send(new FileContentsEditedMessage(fileId));
			}

			return new()
			{
				Status = FileContentsWriteStatus.Written,
				UpdatedAt = updatedAt
			};
		}
		finally
		{
			// The ciphertext is a buffer of the writer's own, which the caller does not wipe.
			if (!ReferenceEquals(output, contents))
			{
				output.ZeroMemory();
			}
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Encrypts the contents with the session key of a keeper, if one is given; <c>null</c> reports a refusal.
	/// </summary>
	private byte[]? Encrypt(Guid? keeperId, byte[] contents)
	{
		// Empty content is never encrypted, as every reader takes it as it is.
		if (keeperId is not { } id || contents.IsEmpty())
		{
			return contents;
		}

		return _contentCipher.TryEncrypt(
			id,
			ContentIdentity.Contents,
			contents);
	}
	#endregion
}
