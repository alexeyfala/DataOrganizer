using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Infrastructure.Settings.Dto;
using DataOrganizer.Infrastructure.Settings.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.UI.Helpers.Views;
using DataOrganizer.UI.Messages.Documents;
using Serilog;
using System;
using System.Reactive;
using System.Reactive.Subjects;

namespace DataOrganizer.UI.ViewModels.ContentSearch;

/// <summary>
/// View model of the panel that searches the contents of the files.
/// </summary>
internal sealed partial class ContentSearchViewModel : ObservableDisposableBase
{
	#region Properties
	/// <summary>
	/// Asks the search box to take the keyboard focus with its text selected.
	/// </summary>
	public IObservable<Unit> FocusSignal => _focusSignal;

	/// <inheritdoc cref="ContentSearchViewSettings.Height" />
	[ObservableProperty]
	public partial double Height { get; set; }

	/// <summary>
	/// <c>True</c> while the panel is shown.
	/// </summary>
	[ObservableProperty]
	public partial bool IsOpen { get; private set; }

	/// <summary>
	/// Text typed into the search box.
	/// </summary>
	[ObservableProperty]
	public partial string? Text { get; set; }
	#endregion

	#region Auto-Generated Commands
	/// <summary>
	/// Hides the panel.
	/// </summary>
	[RelayCommand]
	private void Hide() => IsOpen = false;

	/// <summary>
	/// Shows the panel, takes over the text selected in the editor and moves the focus to the search box.
	/// </summary>
	[RelayCommand]
	private void Show()
	{
		IsOpen = true;

		SelectedTextMessage request = _messenger.Send(new SelectedTextMessage());

		if (request.HasReceivedResponse)
		{
			Text = request.Response;
		}

		_focusSignal.OnNext(Unit.Default);
	}

	/// <summary>
	/// Shows the hidden panel and hides the shown one.
	/// </summary>
	[RelayCommand]
	private void Toggle()
	{
		if (IsOpen)
		{
			Hide();
		}
		else
		{
			Show();
		}
	}
	#endregion

	#region Data
	/// <summary>
	/// Height of the panel that was never opened.
	/// </summary>
	private const double DefaultHeight = 240.0;

	/// <inheritdoc cref="FocusSignal" />
	private readonly Subject<Unit> _focusSignal = new();

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;

	/// <inheritdoc cref="IMessenger" />
	private readonly IMessenger _messenger;

	/// <inheritdoc cref="IWindowSettingsStore" />
	private readonly IWindowSettingsStore _windowSettings;
	#endregion

	#region Constructors
	/// <summary>
	/// Reads the height kept from the last start; one that is missing or cannot size a view is the default one.
	/// </summary>
	public ContentSearchViewModel(
		ILogger logger,
		IMessenger messenger,
		IWindowSettingsStore windowSettings)
	{
		_logger = logger;

		_messenger = messenger;

		_windowSettings = windowSettings;

		Height = windowSettings.Read<ContentSearchViewSettings>() is { } settings && ViewLengthHelper.IsUsable(settings.Height)
			? settings.Height
			: DefaultHeight;

		_disposables.Add(_focusSignal);
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void AfterDispose()
	{
		base.AfterDispose();

		SaveSettings();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Writes the settings of the panel; a failure only reaches the log, as the window is closing.
	/// </summary>
	private void SaveSettings()
	{
		try
		{
			_windowSettings.Write(new ContentSearchViewSettings
			{
				Height = Height
			});
		}
		catch (Exception ex)
		{
			_logger.LogException(ex);
		}
	}
	#endregion
}
