using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Security.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Properties;
using Serilog;
using System;
using System.Runtime.CompilerServices;
using System.Security.Authentication;
using System.Security.Cryptography;

namespace DataOrganizer.Security.Services;

/// <inheritdoc cref="IEncryptionFailureReporter" />
internal sealed class EncryptionFailureReporter : IEncryptionFailureReporter
{
	#region Data
	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;

	/// <inheritdoc cref="INotificationService" />
	private readonly INotificationService _notification;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="EncryptionFailureReporter" /> class.
	/// </summary>
	public EncryptionFailureReporter(ILogger logger, INotificationService notification)
	{
		_logger = logger;

		_notification = notification;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public void Report(Exception exception, [CallerMemberName] string callerName = "")
	{
		if (exception is InvalidCredentialException)
		{
			_logger.LogWarning(
				$"The password, or the derivation cost and the salt beside it, has been rejected: {callerName}");

			_notification.ShowErrorSnackbar(Strings.IncorrectPassword);

			return;
		}

		_logger.LogException(exception, breakInDebugger: false);

		string text = exception is CryptographicException
			? Strings.EncryptedDataIsDamaged
			: Strings.FailedToProcessContents;

		_notification.ShowErrorSnackbar(text);
	}
	#endregion
}
