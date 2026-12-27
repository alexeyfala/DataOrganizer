using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.Editor.Extensions;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Enums;
using DataOrganizer.Hierarchy.Extensions;
using DataOrganizer.Hierarchy.Interfaces;
using DataOrganizer.Infrastructure.DialogContracts.Constants;
using DataOrganizer.Infrastructure.DialogContracts.Interfaces;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Security.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Properties;
using DataOrganizer.SystemIntegration.FileExecution.Interfaces;
using DataOrganizer.Workflows.HierarchyScenarios.Interfaces;
using Serilog;
using System.Linq;
using System.Threading.Tasks;

namespace DataOrganizer.Workflows.HierarchyScenarios.Services;

/// <inheritdoc cref="IProtectionScenarios" />
internal sealed class ProtectionScenarios : IProtectionScenarios
{
	#region Data
	/// <inheritdoc cref="IAutoLockControl" />
	private readonly IAutoLockControl _autoLockControl;

	/// <inheritdoc cref="IContentVisibility" />
	private readonly IContentVisibility _contentVisibility;

	/// <inheritdoc cref="IDialogCloser" />
	private readonly IDialogCloser _dialogCloser;

	/// <inheritdoc cref="IFolderProtection" />
	private readonly IFolderProtection _folderProtection;

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;

	/// <inheritdoc cref="IMessenger" />
	private readonly IMessenger _messenger;

	/// <inheritdoc cref="INotificationService" />
	private readonly INotificationService _notification;

	/// <inheritdoc cref="IOpenFilesCloser" />
	private readonly IOpenFilesCloser _openFilesCloser;

	/// <inheritdoc cref="ISessionEditorTabs" />
	private readonly ISessionEditorTabs _sessionEditorTabs;

	/// <inheritdoc cref="ISessionHierarchy" />
	private readonly ISessionHierarchy _sessionHierarchy;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="ProtectionScenarios" /> class.
	/// </summary>
	public ProtectionScenarios(
		IAutoLockControl autoLockControl,
		IContentVisibility contentVisibility,
		IDialogCloser dialogCloser,
		IFolderProtection folderProtection,
		ILogger logger,
		IMessenger messenger,
		INotificationService notification,
		IOpenFilesCloser openFilesCloser,
		ISessionEditorTabs sessionEditorTabs,
		ISessionHierarchy sessionHierarchy)
	{
		_autoLockControl = autoLockControl;

		_contentVisibility = contentVisibility;

		_dialogCloser = dialogCloser;

		_folderProtection = folderProtection;

		_logger = logger;

		_messenger = messenger;

		_notification = notification;

		_openFilesCloser = openFilesCloser;

		_sessionEditorTabs = sessionEditorTabs;

		_sessionHierarchy = sessionHierarchy;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public async Task ChangePasswordAsync(FolderDto folder)
	{
		if (!await _openFilesCloser
			.TryCloseAsync([.. folder.Children.GetFilesBy(static x => x.IsOpened())])
			.ConfigureAwait(true))
		{
			return;
		}

		_logger.LogInformation("Change password of the folder");

		await _folderProtection
			.ChangePasswordAsync(folder)
			.ConfigureAwait(false);
	}

	/// <inheritdoc />
	public async Task DecryptFolderAsync(FolderDto folder)
	{
		if (await TryCloseFilesOfAsync(folder).ConfigureAwait(true) is not { } files)
		{
			return;
		}

		_logger.LogInformation("Decrypt files in a folder");

		await _folderProtection
			.DecryptFolderAsync(folder, files)
			.ConfigureAwait(false);
	}

	/// <inheritdoc />
	public async Task EncryptFolderAsync(FolderDto folder)
	{
		if (await TryCloseFilesOfAsync(folder).ConfigureAwait(true) is not { } files)
		{
			return;
		}

		_logger.LogInformation("Encrypt files in a folder");

		await _folderProtection
			.EncryptFolderAsync(folder, files)
			.ConfigureAwait(false);
	}

	/// <inheritdoc />
	public async Task<bool> HideAllContentsAsync()
	{
		if (!await TryFlushEditorsAsync().ConfigureAwait(true))
		{
			return false;
		}

		if (!await _openFilesCloser
			.TryCloseAsync(GetOpenDecryptedFiles())
			.ConfigureAwait(true))
		{
			return false;
		}

		_contentVisibility.HideAllContents(_sessionHierarchy.Hierarchy);

		_autoLockControl.RefreshAutoLock();

		return true;
	}

	/// <inheritdoc />
	public async Task<bool> HideFileContentsAsync(FileDto file)
	{
		if (!await TryFlushEditorsAsync().ConfigureAwait(true))
		{
			return false;
		}

		if (!await _openFilesCloser
			.TryCloseAsync(file.IsOpened() ? [file] : [])
			.ConfigureAwait(true))
		{
			return false;
		}

		_logger.LogInformation("Hide file contents");

		_contentVisibility.HideFileContents(file);

		_autoLockControl.RefreshAutoLock();

		return true;
	}

	/// <inheritdoc />
	public async Task<bool> HideFolderContentsAsync(FolderDto folder)
	{
		if (!await TryFlushEditorsAsync().ConfigureAwait(true))
		{
			return false;
		}

		if (!await _openFilesCloser
			.TryCloseAsync([.. folder.Children.GetFilesBy(static x => x.IsOpened())])
			.ConfigureAwait(true))
		{
			return false;
		}

		_logger.LogInformation("Hide files in a folder");

		_contentVisibility.HideFolderContents(folder);

		_autoLockControl.RefreshAutoLock();

		return true;
	}

	/// <inheritdoc />
	public async Task LockAsync()
	{
		_logger.LogInformation("Auto-lock: hiding the decrypted contents");

		// First, so that no answer of the dialog comes while the editors save and close.
		_dialogCloser.CloseSensitive(DialogHostIdentifiers.Main);

		// Unlike hiding by hand, the lock is not called off by an editor that failed to persist its changes.
		await _messenger
			.FlushEditorsAsync()
			.ConfigureAwait(true);

		_openFilesCloser.Close(GetOpenDecryptedFiles());

		DropDecryptedTabs();

		_contentVisibility.HideAllContents(_sessionHierarchy.Hierarchy);

		_autoLockControl.RefreshAutoLock();

		_notification.ShowInformationSnackbar(Strings.ContentsHiddenByAutoLock);
	}

	/// <inheritdoc />
	public async Task<bool> ShowFileContentsAsync(FileDto file)
	{
		_logger.LogInformation("Show file contents");

		if (!await _contentVisibility
			.ShowFileContentsAsync(file)
			.ConfigureAwait(true))
		{
			return false;
		}

		_autoLockControl.RefreshAutoLock();

		return true;
	}

	/// <inheritdoc />
	public async Task<bool> ShowFolderContentsAsync(FolderDto folder)
	{
		if (await TryCloseFilesOfAsync(folder).ConfigureAwait(true) is null)
		{
			return false;
		}

		_logger.LogInformation("Show file contents in a folder");

		await _contentVisibility
			.ShowFolderContentsAsync(folder)
			.ConfigureAwait(true);

		_autoLockControl.RefreshAutoLock();

		return true;
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Drops the decrypted files from the tabs that wait in the work session.
	/// </summary>
	private void DropDecryptedTabs()
	{
		if (_sessionEditorTabs.EditorTabs is not { } tabs)
		{
			return;
		}

		FileDto[] decrypted = [.. tabs.Files.Where(static x => x.EncryptionStatus == EncryptionStatus.Decrypted)];

		// No editor shows these tabs, so their files are unmarked here.
		decrypted.ForEach(static x => x.IsEditing = false);

		_sessionEditorTabs.EditorTabs = new()
		{
			Files = [.. tabs.Files.Except(decrypted)],
			PreviousFile = tabs.PreviousFile,
			SelectedFile = tabs.SelectedFile
		};
	}

	/// <summary>
	/// Returns the decrypted files that are open in the editor or in the operating system.
	/// </summary>
	private FileDto[] GetOpenDecryptedFiles()
	{
		return [.. _sessionHierarchy
			.Hierarchy
			.GetFilesBy(static x => x.IsOpened() && x.EncryptionStatus == EncryptionStatus.Decrypted)];
	}

	/// <summary>
	/// Returns the files of a folder once their open ones are closed; <c>null</c> when the folder has no files, which the
	/// user is told, or when the user keeps the files open.
	/// </summary>
	private async Task<FileDto[]?> TryCloseFilesOfAsync(FolderDto folder)
	{
		FileDto[] files = [.. folder
			.Children
			.GetFiles()];

		if (files.IsEmpty())
		{
			_notification.ShowInformationSnackbar(Strings.MissingFiles);

			return null;
		}

		if (!await _openFilesCloser
			.TryCloseAsync([.. files.Where(static x => x.IsOpened())])
			.ConfigureAwait(true))
		{
			return null;
		}

		return files;
	}

	/// <summary>
	/// Persists the pending changes of the open editors before the key is dropped; <c>False</c> reports the failure to
	/// the user and keeps the caller from hiding anything.
	/// </summary>
	private async Task<bool> TryFlushEditorsAsync()
	{
		if (await _messenger
			.FlushEditorsAsync()
			.ConfigureAwait(true))
		{
			return true;
		}

		_logger.LogWarning("Contents are not hidden: an editor failed to persist its changes");

		_notification.ShowErrorSnackbar(Strings.FailedToProcessContents);

		return false;
	}
	#endregion
}
