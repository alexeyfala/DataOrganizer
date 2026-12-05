using CommunityToolkit.Mvvm.Input;
using DataOrganizer.Database.Repository.Dto;
using DataOrganizer.Infrastructure.DialogContracts.Interfaces;
using System.Collections.ObjectModel;

namespace DataOrganizer.UI.ViewModels.Dialogs;

/// <summary>
/// View model for <c>PropertiesView</c>.
/// </summary>
internal sealed partial class PropertiesViewModel
{
	#region Properties
	/// <summary>
	/// Text shown above the properties.
	/// </summary>
	public string Header { get; set; } = string.Empty;

	/// <summary>
	/// The list of properties.
	/// </summary>
	public ObservableCollection<PropertyDescription> Properties { get; } = [];
	#endregion

	#region Auto-Generated Commands
	/// <summary>
	/// Closes the dialog.
	/// </summary>
	[RelayCommand]
	private void Close() => _dialogHostCloser.Close();
	#endregion

	#region Data
	/// <inheritdoc cref="IDialogHostCloser" />
	private readonly IDialogHostCloser _dialogHostCloser;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="PropertiesViewModel" /> class.
	/// </summary>
	public PropertiesViewModel(IDialogHostCloser dialogHostCloser) => _dialogHostCloser = dialogHostCloser;
	#endregion
}
