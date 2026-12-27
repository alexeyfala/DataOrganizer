using Avalonia.Controls;
using DataOrganizer.Infrastructure.DialogContracts.Interfaces;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.UI.Interfaces;
using DialogHostAvalonia;
using System.Threading.Tasks;

namespace DataOrganizer.UI.Services.Dialogs;

/// <inheritdoc cref="IDialogCloser" />
internal sealed class DialogCloser : IDialogCloser
{
	#region Data
	/// <inheritdoc cref="IDialogHostFinder" />
	private readonly IDialogHostFinder _dialogHostFinder;

	/// <inheritdoc cref="IUiTimer" />
	private readonly IUiTimer _uiTimer;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="DialogCloser" /> class.
	/// </summary>
	public DialogCloser(IDialogHostFinder dialogHostFinder, IUiTimer uiTimer)
	{
		_dialogHostFinder = dialogHostFinder;

		_uiTimer = uiTimer;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public Task CloseAsync(string dialogHostIdentifier)
	{
		if (FindSession(dialogHostIdentifier) is not { } session)
		{
			return Task.CompletedTask;
		}

		session.Close();

		return new ShownDialog(session.Host, _uiTimer).WaitUntilHiddenAsync();
	}

	/// <inheritdoc />
	public void CloseSensitive(string dialogHostIdentifier)
	{
		if (FindSession(dialogHostIdentifier) is { Content: Control { DataContext: ISensitiveDialog { IsSensitive: true } } } session)
		{
			session.Close();
		}
	}

	/// <inheritdoc />
	public IShownDialog? FindShownDialog(string dialogHostIdentifier)
	{
		return FindSession(dialogHostIdentifier) is { } session
			? new ShownDialog(session.Host, _uiTimer)
			: null;
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the session of the dialog that the host with <paramref name="dialogHostIdentifier" /> shows; <c>null</c> when it
	/// shows none.
	/// </summary>
	private DialogSession? FindSession(string dialogHostIdentifier)
	{
		// The static members of DialogHost do not see a host inside a closed popup, as it has left the visual tree.
		return _dialogHostFinder
			.FindDialogHost(dialogHostIdentifier)?
			.CurrentSession;
	}
	#endregion
}
