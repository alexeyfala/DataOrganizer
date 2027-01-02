using Avalonia.Controls;
using Avalonia.Interactivity;
using DataOrganizer.Infrastructure.AppInstance.Interfaces;
using DataOrganizer.Infrastructure.Settings.Dto;
using DataOrganizer.Infrastructure.Settings.Interfaces;
using DataOrganizer.Infrastructure.WindowContracts.Interfaces;
using DataOrganizer.Shared.Common;
using DataOrganizer.Shared.Properties;
using DataOrganizer.UI.Helpers.Views;
using DataOrganizer.UI.Interfaces.Views;
using DataOrganizer.UI.ViewModels.Windows;
using DataOrganizer.UI.Windows;
using System;
using System.Diagnostics;
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using System.Threading.Tasks;

namespace DataOrganizer.UI.Services.Views;

/// <inheritdoc cref="IConsoleWindowHost" />
internal sealed class ConsoleWindowHost : IConsoleWindowHost, IDisposable
{
	#region Data
	/// <inheritdoc cref="IAppEnvironment" />
	private readonly IAppEnvironment _appEnvironment;

	/// <inheritdoc cref="IViewFactory" />
	private readonly IViewFactory _viewFactory;

	/// <inheritdoc cref="ConsoleViewModel" />
	private readonly ConsoleViewModel _viewModel;

	/// <inheritdoc cref="IWindowCloser" />
	private readonly IWindowCloser _windowCloser;

	/// <inheritdoc cref="IWindowSettingsStore" />
	private readonly IWindowSettingsStore _windowSettings;
	#endregion

	#region Constructors
	/// <summary>
	/// Creates the view model of the console.
	/// </summary>
	public ConsoleWindowHost(
		IAppEnvironment appEnvironment,
		IViewFactory viewFactory,
		IWindowCloser windowCloser,
		IWindowSettingsStore windowSettings)
	{
		_appEnvironment = appEnvironment;

		_viewFactory = viewFactory;

		_viewModel = viewFactory.CreateViewModel<ConsoleViewModel>();

		_windowCloser = windowCloser;

		_windowSettings = windowSettings;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public Task ConfigureAndShowAsync()
	{
		ConsoleWindow window = _viewFactory.CreateWindow<ConsoleWindow>(_viewModel);

		window.Title = $"{_appEnvironment.GetAppInstanceName()} - {Strings.Console} - {AppInfo.AppVersion}";

		// A console without stored settings opens with the default placement, flush in the lower right corner.
		WindowPlacementHelper.Restore(
			window,
			_windowSettings.Read<ConsoleWindowSettings>() ?? new(),
			WindowPlacementHelper.PlaceFlushAtLowerRight);

		Observable
			.FromEventPattern<EventHandler<WindowClosingEventArgs>, WindowClosingEventArgs>(
				x => window.Closing += x,
				x => window.Closing -= x)
			.Subscribe(_ =>
			{
				try
				{
					if (_viewModel.IsSaved)
					{
						return;
					}

					ConsoleWindowSettings settings = new()
					{
						FontSize = _viewModel.FontSize,
						IsTopmost = window.Topmost,
						WordWrap = _viewModel.WordWrap,
						WindowState = window.Placement.ShowState,
						Size = window.Placement.Size,
						X = window.Placement.Position.X,
						Y = window.Placement.Position.Y
					};

					_windowSettings.Write(settings);

					_viewModel.IsSaved = true;

					_windowCloser.CloseAllWindows();
				}
				catch (Exception ex)
				{
					Trace.WriteLine(ex.ToStringDemystified());
				}
			});

		Task loaded = window
			.GetObservable(Control.LoadedEvent)
			.FirstAsync()
			.ToTask();

		window.Show();

		return loaded;
	}

	/// <inheritdoc />
	public void Dispose() => _viewModel.Dispose();
	#endregion
}
