using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Shared.Extensions;
using Serilog;
using System.Collections.ObjectModel;
using System.Linq;

namespace DataOrganizer.UI.ViewModels;

/// <summary>
/// View model for <c>EditingFilesView</c>.
/// </summary>
internal sealed partial class EditingFilesViewModel : ObservableObject
{
	#region Properties
	/// <summary>
	/// <c>True</c> when a closed tab hands the keyboard focus on to the tab in its place.
	/// </summary>
	[ObservableProperty]
	public partial bool HandsFocusOn { get; private set; } = true;

	/// <summary>
	/// Files opened in the editor.
	/// </summary>
	public ObservableCollection<FileDto> Items { get; } = [];

	/// <summary>
	/// File of the tab Ctrl+Tab goes back to.
	/// </summary>
	[ObservableProperty]
	public partial FileDto? PreviousFile { get; set; }

	/// <summary>
	/// Index of the selected tab.
	/// </summary>
	[ObservableProperty]
	public partial int SelectedIndex { get; set; }

	/// <summary>
	/// Files of the tabs with the selected one and the one Ctrl+Tab goes back to.
	/// </summary>
	public EditorTabsState State => new()
	{
		Files = [.. Items],
		// A closed file is no way back.
		PreviousFile = PreviousFile is { } file && Items.Contains(file) ? file : null,
		SelectedFile = Items.ElementAtOrDefault(SelectedIndex)
	};
	#endregion

	#region Auto-Generated Commands
	/// <summary>
	/// Closes the tab of a file.
	/// </summary>
	[RelayCommand]
	internal void CloseTab(FileDto dto)
	{
		if (dto is null)
		{
			return;
		}

		CloseTabCore(dto, handsFocusOn: true);
	}

	/// <summary>
	/// Opens the tabs that the work session keeps for the editor.
	/// </summary>
	[RelayCommand]
	private void RestoreTabs()
	{
		if (_sessionEditorTabs.EditorTabs is not { } tabs)
		{
			return;
		}

		Restore(tabs);
	}
	#endregion

	#region Data
	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;

	/// <inheritdoc cref="ISessionEditorTabs" />
	private readonly ISessionEditorTabs _sessionEditorTabs;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="EditingFilesViewModel" /> class.
	/// </summary>
	public EditingFilesViewModel(ILogger logger, ISessionEditorTabs sessionEditorTabs)
	{
		_logger = logger;

		_sessionEditorTabs = sessionEditorTabs;
	}
	#endregion

	#region Methods
	/// <summary>
	/// Closes editor associated with the object.
	/// </summary>
	public void CloseEditor(FileDto dto) => Items.Remove(dto);

	/// <summary>
	/// Closes the tab of a file from outside the tabs, without handing the keyboard focus on.
	/// </summary>
	public void CloseTabFromOutside(FileDto dto) => CloseTabCore(dto, handsFocusOn: false);

	/// <summary>
	/// Opens a file in built-in the editor.
	/// </summary>
	public void OpenInEditor(FileDto dto)
	{
		if (dto is null)
		{
			return;
		}

		if (dto.IsEditing)
		{
			_logger.LogWarning($"The file is already opened in the built-in editor:{dto.GetPropertyValues(
				true,
				nameof(FileDto.Id),
				nameof(FileDto.Name),
				nameof(FileDto.Kind))}");

			return;
		}

		_logger.LogInformation($"The file needs to be opened in the built-in editor:{dto.GetPropertyValues(
			true,
			nameof(FileDto.Id),
			nameof(FileDto.Name))}");

		dto.IsEditing = true;

		Items.Add(dto);

		SelectedIndex = Items.Count - 1;
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Closes the tab of a file, which hands the keyboard focus on or not.
	/// </summary>
	private void CloseTabCore(FileDto dto, bool handsFocusOn)
	{
		_logger.LogInformation($"Closing opened in editor file:{dto.GetPropertyValues(
			true,
			nameof(FileDto.Id),
			nameof(FileDto.Name),
			nameof(FileDto.Kind))}");

		// Before the tab goes, as the tabs read it while they select the next one.
		HandsFocusOn = handsFocusOn;

		dto.IsEditing = false;

		CloseEditor(dto);
	}

	/// <summary>
	/// Opens the files of the tabs, selects the tab of the selected file and gives Ctrl+Tab its way back.
	/// </summary>
	private void Restore(EditorTabsState state)
	{
		Items.AddRange(state.Files);

		if (state.SelectedFile is { } selected && Items.Contains(selected))
		{
			SelectedIndex = Items.IndexOf(selected);
		}

		// After the selection, so the tabs it passes on its way do not take the place of the previous one.
		PreviousFile = state.PreviousFile;
	}
	#endregion
}
