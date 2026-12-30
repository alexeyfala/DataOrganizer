using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Interfaces;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Documents.Editor.Messages;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Enums;
using DataOrganizer.Hierarchy.Extensions;
using DataOrganizer.Hierarchy.Interfaces;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Helpers;
using DataOrganizer.Shared.Properties;
using Serilog;

namespace DataOrganizer.Documents.ContentSearch.Services;

/// <inheritdoc cref="IMatchOpener" />
internal sealed class MatchOpener : IMatchOpener
{
	#region Data
	/// <inheritdoc cref="IEditorTargetRecorder" />
	private readonly IEditorTargetRecorder _editorTargets;

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;

	/// <inheritdoc cref="IMessenger" />
	private readonly IMessenger _messenger;

	/// <inheritdoc cref="INotificationService" />
	private readonly INotificationService _notification;

	/// <inheritdoc cref="ISessionHierarchy" />
	private readonly ISessionHierarchy _sessionHierarchy;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="MatchOpener" /> class.
	/// </summary>
	public MatchOpener(
		IEditorTargetRecorder editorTargets,
		ILogger logger,
		IMessenger messenger,
		INotificationService notification,
		ISessionHierarchy sessionHierarchy)
	{
		_editorTargets = editorTargets;

		_logger = logger;

		_messenger = messenger;

		_notification = notification;

		_sessionHierarchy = sessionHierarchy;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public void Open(
		FileDto file,
		TextMatch match,
		TextQuery query)
	{
		// The matches of such a file leave the results before the user can choose one, so this is told to the log alone.
		if (file.EncryptionStatus == EncryptionStatus.Encrypted
			|| _sessionHierarchy.Hierarchy.FindById(file.Id) is null)
		{
			_logger.LogWarning($@"The match in file ""{file.Id}"" is not opened: the file is encrypted or deleted.");

			return;
		}

		if (file.IsExecuting)
		{
			_notification.ShowWarningSnackbar($"{Strings.OpenedInTheOperatingSystem}: {QuoteBuilder.Build(file.Name)}");

			return;
		}

		_editorTargets.Set(file.Id, new()
		{
			Offset = match.Offset,
			Query = query
		});

		_messenger.Send(new OpenAtTargetMessage(file));
	}
	#endregion
}
