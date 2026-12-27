using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Hierarchy.Favorites.Messages;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Security.Enums;
using DataOrganizer.Security.Helpers;
using DataOrganizer.Security.Interfaces;
using DataOrganizer.Shared.Properties;
using DataOrganizer.SystemIntegration.Clipboard.Enums;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using System.Threading.Tasks;

namespace DataOrganizer.SystemIntegration.Clipboard.Services;

/// <inheritdoc cref="IClipboardHistoryUnlocker" />
internal sealed class ClipboardHistoryUnlocker : IClipboardHistoryUnlocker
{
	#region Data
	/// <inheritdoc cref="IClipboardLogUnlock" />
	private readonly IClipboardLogUnlock _clipboardLogUnlock;

	/// <inheritdoc cref="IMessenger" />
	private readonly IMessenger _messenger;

	/// <inheritdoc cref="INotificationService" />
	private readonly INotificationService _notification;

	/// <inheritdoc cref="IPasswordPrompt" />
	private readonly IPasswordPrompt _passwordPrompt;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="ClipboardHistoryUnlocker" /> class.
	/// </summary>
	public ClipboardHistoryUnlocker(
		IClipboardLogUnlock clipboardLogUnlock,
		IMessenger messenger,
		INotificationService notification,
		IPasswordPrompt passwordPrompt)
	{
		_clipboardLogUnlock = clipboardLogUnlock;

		_messenger = messenger;

		_notification = notification;

		_passwordPrompt = passwordPrompt;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public async Task UnlockIfRequiredAsync()
	{
		string? label = null;

		while (_clipboardLogUnlock.RequiresUnlock)
		{
			// The first password of the history is created here, every later one is only checked.
			bool hasPassword = _clipboardLogUnlock.HasPassword;

			// Stryker disable once all : the wording of the prompt
			label ??= hasPassword
				? Strings.Password
				: Strings.NewPassword;

			// The favorites window shows a dialog only over its open popup.
			_messenger.Send(new ShowFavoritesMessage());

			using PinnedSecret password = await _passwordPrompt.RequestPasswordAsync(
				header: Strings.ClipboardHistory,
				label: label,
				description: hasPassword
					? Strings.SavedHistoryPasswordDescription
					: Strings.NewSavedHistoryPasswordDescription,
				mode: hasPassword
					? PasswordPromptMode.Verify
					: PasswordPromptMode.Create).ConfigureAwait(true);

			if (password.IsEmpty)
			{
				return;
			}

			using PinnedBuffer passwordBytes = password.ToUtf8Buffer();

			ClipboardLogStatus status = await _clipboardLogUnlock
				.TryUnlockAndMergeAsync(passwordBytes)
				.ConfigureAwait(true);

			// Stryker disable once Block,Statement : only an error message follows
			if (status == ClipboardLogStatus.Unlocked)
			{
				return;
			}

			// Only a wrong password is worth asking again; the rest no password can fix.
			if (status != ClipboardLogStatus.WrongPassword)
			{
				// Stryker disable once all : the wording of the message
				string text = status == ClipboardLogStatus.Damaged
					? Strings.EncryptedDataIsDamaged
					: Strings.FailedToUnlockClipboardHistory;

				_notification.ShowErrorSnackbar(text);

				return;
			}

			// Stryker disable once all : the wording of the prompt
			label = $"{Strings.IncorrectPassword}. {Strings.TryAgain}";
		}
	}
	#endregion
}
