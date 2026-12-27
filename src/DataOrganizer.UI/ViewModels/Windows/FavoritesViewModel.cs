using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.Editor.Messages;
using DataOrganizer.Hierarchy.Favorites.Dto;
using DataOrganizer.Hierarchy.Favorites.Helpers;
using DataOrganizer.Hierarchy.Favorites.Messages;
using DataOrganizer.Hierarchy.Interfaces;
using DataOrganizer.Infrastructure.AppUpdates.Messages;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Infrastructure.DialogContracts.Constants;
using DataOrganizer.Infrastructure.DialogContracts.Interfaces;
using DataOrganizer.Infrastructure.Settings.Dto;
using DataOrganizer.Infrastructure.Settings.Interfaces;
using DataOrganizer.Infrastructure.WindowContracts.Interfaces;
using DataOrganizer.Security.Messages;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Threading.Enums;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.SystemIntegration.FileExecution.Interfaces;
using DataOrganizer.UI.Enums;
using DataOrganizer.UI.Helpers.Views;
using DataOrganizer.UI.Interfaces.Views;
using DataOrganizer.UI.Messages.Documents;
using DataOrganizer.Workflows.HierarchyScenarios.Interfaces;
using Serilog;
using System.Linq;
using System.Threading.Tasks;

namespace DataOrganizer.UI.ViewModels.Windows;

/// <summary>
/// View model for <c>FavoritesWindow</c>.
/// </summary>
internal sealed partial class FavoritesViewModel :
	ViewModelBase,
	IRecipient<ConfirmUpdateMessage>,
	IRecipient<SessionAutoLockedMessage>,
	IRecipient<ShowContentSearchMessage>,
	IRecipient<ShowFavoritesMessage>,
	IRecipient<ShowInEditorMessage>
{
	#region Properties
	/// <inheritdoc cref="FavoritesViewSettings" />
	public FavoritesViewSettings FavoritesSettings { get; } = new();

	/// <summary>
	/// <c>True</c> when the popup should be fixed.
	/// </summary>
	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(ShowPopupOnHoverCommand))]
	public partial bool IsPopupFixed { get; set; }

	/// <summary>
	/// Controls the display of the popup panel.
	/// </summary>
	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(ShowPopupOnHoverCommand))]
	public partial bool IsPopupOpen { get; set; }

	/// <summary>
	/// <c>True</c> when opening the popup on hover is enabled in settings.
	/// </summary>
	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(ShowPopupOnHoverCommand))]
	public partial bool IsShowOnHoverEnabled { get; set; }

	/// <inheritdoc cref="FavoritesPopupContentKind" />
	[ObservableProperty]
	public partial FavoritesPopupContentKind PopupContent { get; set; }

	/// <inheritdoc cref="FavoritesWindowSettings.PopupHeight" />
	[ObservableProperty]
	public partial double PopupHeight { get; set; }

	/// <inheritdoc cref="FavoritesWindowSettings.PopupWidth" />
	[ObservableProperty]
	public partial double PopupWidth { get; set; }

	/// <summary>
	/// The favorites while the popup shows them.
	/// </summary>
	[ObservableProperty]
	public partial SelectedFavoritesViewModel? SelectedFavorites { get; private set; }
	#endregion

	#region Partial
	/// <summary>
	/// Called when <see cref="IsPopupFixed" /> changes.
	/// </summary>
	partial void OnIsPopupFixedChanged(bool value)
	{
		if (!value)
		{
			IsPopupOpen = false;

			return;
		}

		// A popup opened unfixed holds a light-dismiss overlay that is released only on close, and the
		// overlay stops dismissing the popup once it is fixed, swallowing every press over the window.
		IsPopupOpen = false;

		// The RestorePopupContent method must be executed in UiPriority.Background
		// otherwise the UI will freeze.
		_dispatcher.Post(RestorePopupContent, UiPriority.Background);
	}

	/// <summary>
	/// Called when <see cref="IsPopupOpen" /> changes.
	/// </summary>
	partial void OnIsPopupOpenChanged(bool value)
	{
		if (value)
		{
			return;
		}

		SaveContent();

		PopupContent = FavoritesPopupContentKind.None;

		UpdateCommands();

		_exceptionHandler.Watch(_dialogCloser.CloseAsync(DialogHostIdentifiers.Main));
	}

	/// <summary>
	/// Called when <see cref="PopupContent" /> changes.
	/// </summary>
	partial void OnPopupContentChanged(FavoritesPopupContentKind oldValue, FavoritesPopupContentKind newValue)
	{
		_previousPopupContent = oldValue;

		if (oldValue == FavoritesPopupContentKind.CopyHistory)
		{
			CloseCopyHistoryList();
		}
		else if (oldValue == FavoritesPopupContentKind.Favorites)
		{
			CloseSelectedFavorites();
		}

		if (newValue == FavoritesPopupContentKind.CopyHistory)
		{
			OpenCopyHistoryList();
		}
		else if (newValue == FavoritesPopupContentKind.Favorites)
		{
			OpenSelectedFavorites();
		}
	}
	#endregion

	#region Auto-Generated Commands
	/// <summary>
	/// Closes the popup by Esc key.
	/// </summary>
	[RelayCommand]
	internal void ClosePopupByEsc()
	{
		IsPopupFixed = false;

		IsPopupOpen = false;
	}

	/// <summary>
	/// Displays the favorites in the popup panel.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanShowFavorites))]
	internal void ShowFavorites()
	{
		_logger.LogInformation("Show favorites");

		SaveContent();

		ShowContentInPopup(FavoritesPopupContentKind.Favorites);
	}

	/// <summary>
	/// Opens the popup with the restored content on hovering over the fix toggle.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanShowPopupOnHover))]
	internal void ShowPopupOnHover() => _dispatcher.Post(RestorePopupContent, UiPriority.Background);

	/// <summary>
	/// Displays the copy history in the popup panel.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanShowCopyHistory))]
	private void ShowCopyHistory()
	{
		_logger.LogInformation("Show copy history");

		SaveContent();

		ShowContentInPopup(FavoritesPopupContentKind.CopyHistory);
	}

	/// <summary>
	/// Displays the "Editor" window.
	/// </summary>
	[RelayCommand]
	private void ShowEditor() => _mainWindowLauncher.SwitchToEditor();
	#endregion

	#region Data
	/// <inheritdoc cref="IConfirmationPrompt" />
	private readonly IConfirmationPrompt _confirmationPrompt;

	/// <inheritdoc cref="IDialogCloser" />
	private readonly IDialogCloser _dialogCloser;

	/// <inheritdoc cref="IDispatcherAccessor" />
	private readonly IDispatcherAccessor _dispatcher;

	/// <inheritdoc cref="IMainWindowActivator" />
	private readonly IMainWindowActivator _mainWindowActivator;

	/// <inheritdoc cref="IMainWindowLauncher" />
	private readonly IMainWindowLauncher _mainWindowLauncher;

	/// <inheritdoc cref="IProtectionScenarios" />
	private readonly IProtectionScenarios _protectionScenarios;

	/// <summary>
	/// Previous <see cref="PopupContent" /> value.
	/// </summary>
	private FavoritesPopupContentKind _previousPopupContent;
	#endregion

	#region Constructors
	/// <summary>
	/// Reads whether the favorites show on hover and gathers the categories of the hierarchy.
	/// </summary>
	public FavoritesViewModel(
		IAppSettingsStore settingsStore,
		IConfirmationPrompt confirmationPrompt,
		ICopyHistory copyHistory,
		IDialogCloser dialogCloser,
		IDispatcherAccessor dispatcher,
		IExecutingFiles executingFiles,
		ILogger logger,
		IMainWindowActivator mainWindowActivator,
		IMainWindowLauncher mainWindowLauncher,
		IMessenger messenger,
		IProtectionScenarios protectionScenarios,
		ISecondaryWindowLauncher secondaryWindowLauncher,
		ISessionHierarchy sessionHierarchy,
		ITaskExceptionHandler exceptionHandler,
		IViewModelFactory viewModelFactory) : base(
			settingsStore,
			copyHistory,
			executingFiles,
			logger,
			messenger,
			secondaryWindowLauncher,
			sessionHierarchy,
			exceptionHandler,
			viewModelFactory)
	{
		_confirmationPrompt = confirmationPrompt;

		_dialogCloser = dialogCloser;

		_dispatcher = dispatcher;

		_mainWindowActivator = mainWindowActivator;

		_mainWindowLauncher = mainWindowLauncher;

		_protectionScenarios = protectionScenarios;

		IsShowOnHoverEnabled = settingsStore.Settings is { ShowFavoritesOnHover: true };

		FavoritesSettings
			.Categories
			.AddRange(FavoriteCategories.Gather(Hierarchy));
	}
	#endregion

	#region Methods
	/// <summary>
	/// Restores the popup size, if stored, and the favorites from the stored settings; a size or a width that was never
	/// stored or cannot size a view is the default one.
	/// </summary>
	public void Initialize(FavoritesWindowSettings? windowSettings, FavoritesViewSettings favoritesSettings)
	{
		if (windowSettings is not null
			&& ViewLengthHelper.IsUsable(windowSettings.PopupWidth)
			&& ViewLengthHelper.IsUsable(windowSettings.PopupHeight))
		{
			PopupWidth = windowSettings.PopupWidth;

			PopupHeight = windowSettings.PopupHeight;
		}
		else
		{
			SetDefaultPopupSize();
		}

		if (ViewLengthHelper.IsUsable(favoritesSettings.NavigationColumnWidth))
		{
			FavoritesSettings.NavigationColumnWidth = favoritesSettings.NavigationColumnWidth;
		}
		else
		{
			SetDefaultNavigationColumnWidth();
		}

		FavoritesSettings.SelectedCategoryId = favoritesSettings.SelectedCategoryId;

		// A file edited by hand may hold a null pair, which its reading lets through.
		FavoritesSettings
			.SelectedPairs
			.ClearAddRange(favoritesSettings.SelectedPairs.OfType<FavoriteSelection>());

		FavoritesSettings
			.OrderedCategoryIds
			.ClearAddRange(favoritesSettings.OrderedCategoryIds);
	}

	/// <inheritdoc />
	public void Receive(ConfirmUpdateMessage message) => message.Reply(ConfirmUpdateAsync(message.Text));

	/// <inheritdoc />
	public void Receive(SessionAutoLockedMessage message) => _exceptionHandler.Watch(_protectionScenarios.LockAsync());

	/// <inheritdoc />
	public void Receive(ShowContentSearchMessage message)
	{
		// The switch would close an open dialog without its answer.
		if (IsDialogOpen())
		{
			_mainWindowActivator.ActivateMainWindow();

			return;
		}

		_mainWindowLauncher.SwitchToContentSearch(message.Text);
	}

	/// <inheritdoc />
	public void Receive(ShowFavoritesMessage message)
	{
		// An open dialog keeps the content under it.
		if (IsDialogOpen())
		{
			return;
		}

		ShowFavorites();
	}

	/// <inheritdoc />
	public void Receive(ShowInEditorMessage message) => _mainWindowLauncher.SwitchToEditor(message.Id);

	/// <summary>
	/// Saves the favorites while the popup shows them.
	/// </summary>
	public void SaveContent()
	{
		if (PopupContent != FavoritesPopupContentKind.Favorites)
		{
			return;
		}

		SaveFavorites();
	}

	/// <inheritdoc />
	protected override void AfterDispose()
	{
		base.AfterDispose();

		FavoritesSettings
			.Categories
			.ForEach(x => x.Children.Clear());

		FavoritesSettings
			.Categories
			.Clear();

		FavoritesSettings
			.OrderedCategoryIds
			.Clear();

		FavoritesSettings
			.SelectedPairs
			.Clear();

		// Leaving the content disposes its view model.
		PopupContent = FavoritesPopupContentKind.None;
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Validates <see cref="ShowCopyHistoryCommand" />.
	/// </summary>
	private bool CanShowCopyHistory() => PopupContent != FavoritesPopupContentKind.CopyHistory;

	/// <summary>
	/// Validates <see cref="ShowFavoritesCommand" />.
	/// </summary>
	private bool CanShowFavorites() => PopupContent != FavoritesPopupContentKind.Favorites;

	/// <summary>
	/// Validates <see cref="ShowPopupOnHoverCommand" />.
	/// </summary>
	private bool CanShowPopupOnHover() => IsShowOnHoverEnabled && !IsPopupFixed && !IsPopupOpen;

	/// <summary>
	/// Disposes the favorites that the popup no longer shows.
	/// </summary>
	private void CloseSelectedFavorites()
	{
		SelectedFavorites?.Dispose();

		SelectedFavorites = null;
	}

	/// <summary>
	/// Asks whether to open the page of a newer application version, over the favorites shown in the popup.
	/// </summary>
	private Task<bool> ConfirmUpdateAsync(string text)
	{
		// An open dialog keeps the content under it.
		if (IsDialogOpen())
		{
			return Task.FromResult(false);
		}

		bool wasPopupOpen = IsPopupOpen;

		ShowContentInPopup(FavoritesPopupContentKind.Favorites);

		return _dispatcher.PostAsync(async () =>
		{
			try
			{
				return await _confirmationPrompt
					.RequestYesNoAsync(text)
					.ConfigureAwait(true);
			}
			finally
			{
				if (!wasPopupOpen)
				{
					IsPopupOpen = false;
				}
			}
		}, UiPriority.Background);
	}

	/// <summary>
	/// <c>True</c> while a dialog waits for its answer over the content of the popup.
	/// </summary>
	private bool IsDialogOpen() => _dialogCloser.FindShownDialog(DialogHostIdentifiers.Main) is not null;

	/// <summary>
	/// Creates the favorites that the popup starts to show, from the stored settings.
	/// </summary>
	private void OpenSelectedFavorites()
	{
		SelectedFavoritesViewModel favorites = _viewModelFactory.CreateViewModel<SelectedFavoritesViewModel>();

		favorites.Initialize(
			FavoritesSettings.NavigationColumnWidth,
			FavoritesSettings.SelectedCategoryId,
			FavoritesSettings.Categories,
			FavoritesSettings.OrderedCategoryIds,
			FavoritesSettings.SelectedPairs);

		SelectedFavorites = favorites;
	}

	/// <summary>
	/// Restores the content for popup.
	/// </summary>
	private void RestorePopupContent()
	{
		if (_previousPopupContent != FavoritesPopupContentKind.None)
		{
			switch (_previousPopupContent)
			{
				case FavoritesPopupContentKind.CopyHistory:
					ShowCopyHistory();
					break;

				case FavoritesPopupContentKind.Favorites:
					ShowFavorites();
					break;
			}
		}
		else
		{
			ShowFavorites();
		}
	}

	/// <summary>
	/// Stores the current state of the favorites view in <see cref="FavoritesSettings" />.
	/// </summary>
	private void SaveFavorites()
	{
		if (SelectedFavorites is not { } favorites)
		{
			return;
		}

		_logger.LogInformation("Save favorites");

		FavoritesSettings.NavigationColumnWidth = favorites.NavigationColumnWidth;

		if (favorites.SelectedCategory is { } category)
		{
			FavoritesSettings.SelectedCategoryId = category.Id;
		}

		FavoritesSettings
			.SelectedPairs
			.ClearAddRange(favorites.SelectedPairs);

		FavoritesSettings
			.OrderedCategoryIds
			.ClearAddRange(favorites.OrderedCategoryIds);
	}

	/// <summary>
	/// Sets the default <see cref="FavoritesViewSettings.NavigationColumnWidth" />.
	/// </summary>
	private void SetDefaultNavigationColumnWidth()
	{
		FavoritesSettings.NavigationColumnWidth = PopupWidth / 2.0;
	}

	/// <summary>
	/// Sets the default <see cref="PopupHeight" /> and <see cref="PopupWidth" />.
	/// </summary>
	private void SetDefaultPopupSize()
	{
		PopupHeight = 250.0;

		PopupWidth = PopupHeight * 2.0;
	}

	/// <summary>
	/// Shows <paramref name="content"/> in the popup.
	/// </summary>
	private void ShowContentInPopup(FavoritesPopupContentKind content)
	{
		PopupContent = content;

		IsPopupOpen = true;

		UpdateCommands();
	}

	/// <summary>
	/// Re-evaluates the commands that switch the popup content.
	/// </summary>
	private void UpdateCommands()
	{
		ShowFavoritesCommand.NotifyCanExecuteChanged();

		ShowCopyHistoryCommand.NotifyCanExecuteChanged();
	}
	#endregion
}
