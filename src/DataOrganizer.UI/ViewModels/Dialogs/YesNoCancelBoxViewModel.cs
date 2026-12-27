using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Infrastructure.DialogContracts.Enums;
using DataOrganizer.Infrastructure.DialogContracts.Interfaces;
using DataOrganizer.UI.Interfaces;
using System;
using System.Threading.Tasks;

namespace DataOrganizer.UI.ViewModels.Dialogs;

/// <summary>
/// View model for <c>YesNoCancelBoxView</c>.
/// </summary>
internal sealed partial class YesNoCancelBoxViewModel : AsyncResultViewModelBase<YesNoCancelAnswer>, ISensitiveDialog
{
	#region Properties
	/// <summary>
	/// <c>True</c> when the Escape key activates the "Cancel" button.
	/// </summary>
	[ObservableProperty]
	public partial bool CancelButtonHandlesEscape { get; set; }

	/// <summary>
	/// <c>True</c> when the "Cancel" button is visible.
	/// </summary>
	[ObservableProperty]
	public partial bool IsCancelButtonVisible { get; set; }

	/// <summary>
	/// <c>True</c> when the "No" button is visible.
	/// </summary>
	[ObservableProperty]
	public partial bool IsNoButtonVisible { get; set; }

	/// <inheritdoc />
	public bool IsSensitive { get; set; }

	/// <summary>
	/// <c>True</c> when the Escape key activates the "No" button.
	/// </summary>
	[ObservableProperty]
	public partial bool NoButtonHandlesEscape { get; set; }

	/// <summary>
	/// The question put to the user.
	/// </summary>
	[ObservableProperty]
	public partial string? Text { get; set; }
	#endregion

	#region Auto-Generated Commands
	/// <summary>
	/// Handles "Cancel" button pressed.
	/// </summary>
	[RelayCommand]
	private Task CancelButtonPressedAsync() => SetResultAsync(YesNoCancelAnswer.Cancel);

	/// <summary>
	/// Handles "No" button pressed.
	/// </summary>
	[RelayCommand]
	private Task NoButtonPressedAsync() => SetResultAsync(YesNoCancelAnswer.No);

	/// <summary>
	/// Handles "Yes" button pressed.
	/// </summary>
	[RelayCommand]
	private Task YesButtonPressedAsync() => SetResultAsync(YesNoCancelAnswer.Yes);
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="YesNoCancelBoxViewModel" /> class.
	/// </summary>
	public YesNoCancelBoxViewModel(IDialogCloser dialogCloser, ITaskExceptionHandler exceptionHandler) : base(dialogCloser, exceptionHandler)
	{
	}
	#endregion

	#region Methods
	/// <inheritdoc cref="AsyncResultViewModelBase{TResult}.GetResultAsync" />
	public Task<YesNoCancelAnswer> GetResultAsync(Task dialogClosed, YesNoCancelButtons variant)
	{
		switch (variant)
		{
			case YesNoCancelButtons.YesNo:
				IsNoButtonVisible = true;

				NoButtonHandlesEscape = true;
				break;

			case YesNoCancelButtons.YesCancel:
				IsCancelButtonVisible = true;

				CancelButtonHandlesEscape = true;
				break;

			case YesNoCancelButtons.YesNoCancel:
				IsNoButtonVisible = true;

				IsCancelButtonVisible = true;

				CancelButtonHandlesEscape = true;
				break;

			default:
				throw new ArgumentOutOfRangeException(nameof(variant));
		}

		return GetResultAsync(
			dialogClosed,
			defaultResult: YesNoCancelAnswer.Cancel);
	}
	#endregion
}
