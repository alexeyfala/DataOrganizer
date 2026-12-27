using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Infrastructure.DialogContracts.Interfaces;
using DataOrganizer.UI.Interfaces;
using System.Threading.Tasks;

namespace DataOrganizer.UI.ViewModels.Dialogs;

/// <summary>
/// View model for <c>MultilineTextEditView</c>.
/// </summary>
internal sealed partial class MultilineTextEditViewModel : BooleanAsyncResultViewModel, ISensitiveDialog
{
	#region Properties
	/// <summary>
	/// Text shown above the input field.
	/// </summary>
	[ObservableProperty]
	public partial string? Header { get; set; }

	/// <summary>
	/// <c>True</c> when the edited text belongs to protected contents.
	/// </summary>
	[ObservableProperty]
	public partial bool IsSensitive { get; set; }

	/// <summary>
	/// The text being edited.
	/// </summary>
	[ObservableProperty]
	public partial string? Text { get; set; }
	#endregion

	#region Auto-Generated Commands
	/// <summary>
	/// Closes the dialog and discards the edit.
	/// </summary>
	[RelayCommand]
	private Task CancelAsync() => SetResultAsync(false);

	/// <summary>
	/// Closes the dialog and keeps the edit.
	/// </summary>
	[RelayCommand]
	private Task SaveAsync() => SetResultAsync(true);
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="MultilineTextEditViewModel" /> class.
	/// </summary>
	public MultilineTextEditViewModel(IDialogCloser dialogCloser, ITaskExceptionHandler exceptionHandler) : base(dialogCloser, exceptionHandler)
	{
	}
	#endregion
}
