using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Infrastructure.DialogContracts.Interfaces;
using DataOrganizer.Infrastructure.Settings.Dto;
using DataOrganizer.Infrastructure.Settings.Interfaces;
using DataOrganizer.Shared.Properties;
using System.Threading.Tasks;

namespace DataOrganizer.UI.ViewModels.Dialogs;

/// <summary>
/// View model for <c>EntityCreationView</c>.
/// </summary>
internal sealed partial class EntityCreationViewModel : BooleanAsyncResultViewModel
{
	#region Properties
	/// <summary>
	/// Text shown above the kinds of objects: where the new object goes.
	/// </summary>
	[ObservableProperty]
	public partial string? Header { get; set; }

	/// <inheritdoc cref="EntityCreationViewSettings.IsDatasetSelected" />
	[ObservableProperty]
	public partial bool IsDatasetSelected { get; set; }

	/// <inheritdoc cref="EntityCreationViewSettings.IsFileSelected" />
	[ObservableProperty]
	public partial bool IsFileSelected { get; set; }

	/// <inheritdoc cref="EntityCreationViewSettings.IsFolderSelected" />
	[ObservableProperty]
	public partial bool IsFolderSelected { get; set; }

	/// <inheritdoc cref="EntityCreationViewSettings.Name" />
	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(SaveCommand))]
	public partial string Name { get; set; } = string.Empty;

	/// <summary>
	/// A hint for <see cref="Name" /> input field.
	/// </summary>
	[ObservableProperty]
	public partial string NameInputHint { get; set; } = Strings.Name;
	#endregion

	#region Partial
	/// <summary>
	/// Called when <see cref="IsFileSelected" /> changes.
	/// </summary>
	partial void OnIsFileSelectedChanged(bool value)
	{
		NameInputHint = value
			? Strings.NameAndExtension
			: Strings.Name;
	}
	#endregion

	#region Auto-Generated Commands
	/// <summary>
	/// Closes the dialog without creating anything.
	/// </summary>
	[RelayCommand]
	private Task CancelAsync() => SetResultAsync(false);

	/// <summary>
	/// Closes the dialog and confirms the creation.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanSave))]
	private Task SaveAsync() => SetResultAsync(true);
	#endregion

	#region Data
	/// <inheritdoc cref="IWindowSettingsStore" />
	private readonly IWindowSettingsStore _windowSettings;
	#endregion

	#region Constructors
	/// <summary>
	/// Loads the choices stored from the last use of the dialog.
	/// </summary>
	public EntityCreationViewModel(
		IDialogCloser dialogCloser,
		ITaskExceptionHandler exceptionHandler,
		IWindowSettingsStore windowSettings) : base(dialogCloser, exceptionHandler)
	{
		_windowSettings = windowSettings;

		LoadSettings();
	}
	#endregion

	#region Methods
	/// <summary>
	/// Saves the settings in a file.
	/// </summary>
	public void SaveSettingsToFile()
	{
		EntityCreationViewSettings settings = new()
		{
			IsDatasetSelected = IsDatasetSelected,
			IsFileSelected = IsFileSelected,
			IsFolderSelected = IsFolderSelected,
			Name = Name
		};

		_windowSettings.Write(settings);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Validates <see cref="SaveCommand" />.
	/// </summary>
	private bool CanSave() => !string.IsNullOrWhiteSpace(Name);

	/// <summary>
	/// Initializes the settings from the stored ones.
	/// </summary>
	private void LoadSettings()
	{
		EntityCreationViewSettings settings = _windowSettings.Read<EntityCreationViewSettings>();

		IsFolderSelected = settings.IsFolderSelected;

		IsFileSelected = settings.IsFileSelected;

		IsDatasetSelected = settings.IsDatasetSelected;

		Name = settings.Name;

		if (!IsFolderSelected
			&& !IsFileSelected
			&& !IsDatasetSelected)
		{
			IsFolderSelected = true;
		}
	}
	#endregion
}
