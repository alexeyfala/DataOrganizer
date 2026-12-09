using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Infrastructure.DialogContracts.Interfaces;
using DataOrganizer.Workflows.HierarchyExchange.Enums;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.UI.ViewModels.Dialogs;

/// <summary>
/// View model for <c>ImportListSelectorView</c>.
/// </summary>
internal sealed partial class ImportListSelectorViewModel : AsyncResultViewModelBase<ImportMode>
{
	#region Properties
	/// <summary>
	/// <c>True</c> when the imported objects are appended to the list instead of replacing it.
	/// </summary>
	[ObservableProperty]
	public partial bool AddToList { get; set; } = true;

	/// <summary>
	/// Text shown above the import options.
	/// </summary>
	[ObservableProperty]
	public partial string? Header { get; set; }

	/// <summary>
	/// <c>True</c> when the imported entries replace the current list.
	/// </summary>
	[ObservableProperty]
	public partial bool Replace { get; set; }
	#endregion

	#region Auto-Generated Commands
	/// <summary>
	/// Closes the dialog with the selected import mode.
	/// </summary>
	[RelayCommand]
	private Task ApplyAsync()
	{
		if (Replace)
		{
			return SetResultAsync(ImportMode.Replace);
		}

		if (AddToList)
		{
			return SetResultAsync(ImportMode.Append);
		}

		return SetResultAsync(ImportMode.None);
	}

	/// <summary>
	/// Closes the dialog without importing.
	/// </summary>
	[RelayCommand]
	private Task CancelAsync() => SetResultAsync(ImportMode.None);
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="ImportListSelectorViewModel" /> class.
	/// </summary>
	public ImportListSelectorViewModel(
		IDialogCloser dialogCloser,
		ITaskExceptionHandler exceptionHandler) : base(dialogCloser, exceptionHandler)
	{
	}
	#endregion

	#region Methods
	/// <inheritdoc cref="AsyncResultViewModelBase{TResult}.GetResultAsync" />
	public Task<ImportMode> GetResultAsync(Task dialogClosed, CancellationToken token = default)
	{
		return GetResultAsync(
			dialogClosed,
			defaultResult: ImportMode.None,
			token: token);
	}
	#endregion
}
