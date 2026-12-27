using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Infrastructure.DialogContracts.Dto;
using DataOrganizer.Infrastructure.DialogContracts.Interfaces;
using DataOrganizer.UI.Interfaces;
using System;
using System.Threading.Tasks;

namespace DataOrganizer.UI.ViewModels.Dialogs;

/// <summary>
/// View model for <c>KeyValueInputView</c>.
/// </summary>
internal sealed partial class KeyValueInputViewModel : BooleanAsyncResultViewModel, ISensitiveDialog
{
	#region Properties
	/// <summary>
	/// Text for default button.
	/// </summary>
	[ObservableProperty]
	public partial string? DefaultButtonText { get; set; }

	/// <summary>
	/// Text shown above the input fields.
	/// </summary>
	[ObservableProperty]
	public partial string? Header { get; set; }

	/// <summary>
	/// <c>True</c> when <see cref="Key" /> holds something other than whitespace and its check finds no error.
	/// </summary>
	public bool IsKeyAccepted => !string.IsNullOrWhiteSpace(Key) && KeyError is null;

	/// <summary>
	/// <c>True</c> when the <see cref="Key" /> input field is masked with a reveal button.
	/// </summary>
	[ObservableProperty]
	public partial bool IsKeyMasked { get; set; }

	/// <summary>
	/// <c>True</c> once the user has confirmed by <see cref="SecondaryConfirmText" />.
	/// </summary>
	public bool IsSecondaryConfirmed { get; private set; }

	/// <summary>
	/// <c>True</c> when the edited text belongs to protected contents.
	/// </summary>
	[ObservableProperty]
	public partial bool IsSensitive { get; set; }

	/// <summary>
	/// Specifies the visibility of the <see cref="Value" /> input field.
	/// </summary>
	[ObservableProperty]
	public partial bool IsValueInputVisible { get; set; }

	/// <summary>
	/// <c>True</c> when the <see cref="Value" /> input field is masked with a reveal button.
	/// </summary>
	[ObservableProperty]
	public partial bool IsValueMasked { get; set; }

	/// <summary>
	/// The key being entered.
	/// </summary>
	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
	[NotifyCanExecuteChangedFor(nameof(ConfirmSecondaryCommand))]
	[NotifyPropertyChangedFor(nameof(IsKeyAccepted))]
	public partial string? Key { get; set; }

	/// <summary>
	/// Error of <see cref="Key" />, which its input shows under it; <c>null</c> when its check accepts it.
	/// </summary>
	[ObservableProperty]
	public partial string? KeyError { get; private set; }

	/// <summary>
	/// Hint for the input field <see cref="Key" />.
	/// </summary>
	[ObservableProperty]
	public partial string? KeyHint { get; set; }

	/// <summary>
	/// Text of a second way to confirm, offered in the list of the default button; <c>null</c> for none.
	/// </summary>
	[ObservableProperty]
	public partial string? SecondaryConfirmText { get; set; }

	/// <summary>
	/// The value being entered.
	/// </summary>
	[ObservableProperty]
	public partial string? Value { get; set; }

	/// <summary>
	/// Hint for the input field <see cref="Value" />.
	/// </summary>
	[ObservableProperty]
	public partial string? ValueHint { get; set; }
	#endregion

	#region Partial
	/// <summary>
	/// Called when <see cref="Key" /> changes.
	/// </summary>
	partial void OnKeyChanged(string? value) => ValidateKey();
	#endregion

	#region Auto-Generated Commands
	/// <summary>
	/// Closes the dialog and discards the input.
	/// </summary>
	[RelayCommand]
	private Task CancelAsync() => SetResultAsync(false);

	/// <summary>
	/// Closes the dialog and keeps the input.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanConfirm))]
	private Task ConfirmAsync() => SetResultAsync(true);

	/// <summary>
	/// Closes the dialog and keeps the input, confirmed by <see cref="SecondaryConfirmText" />.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanConfirm))]
	private Task ConfirmSecondaryAsync()
	{
		IsSecondaryConfirmed = true;

		return SetResultAsync(true);
	}
	#endregion

	#region Data
	/// <inheritdoc cref="KeyValueInputParameters.KeyValidator" />
	private Func<string, string?>? _keyValidator;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="KeyValueInputViewModel" /> class.
	/// </summary>
	public KeyValueInputViewModel(IDialogCloser dialogCloser, ITaskExceptionHandler exceptionHandler) : base(dialogCloser, exceptionHandler)
	{
	}
	#endregion

	#region Methods
	/// <summary>
	/// Fills the dialog from the given parameters.
	/// </summary>
	public void Initialize(KeyValueInputParameters parameters)
	{
		// Before the key, so that the given key is checked as it is set.
		_keyValidator = parameters.KeyValidator;

		DefaultButtonText = parameters.DefaultButtonText;

		Header = parameters.Header;

		IsKeyMasked = parameters.MaskKeyInput;

		IsSensitive = parameters.IsSensitive;

		IsValueMasked = parameters.MaskValueInput;

		Key = parameters.Key;

		KeyHint = parameters.KeyHint;

		SecondaryConfirmText = parameters.SecondaryConfirmText;

		Value = parameters.Value;

		ValueHint = parameters.ValueHint;

		IsValueInputVisible = !string.IsNullOrEmpty(parameters.ValueHint);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Validates <see cref="ConfirmCommand" />.
	/// </summary>
	private bool CanConfirm() => IsKeyAccepted;

	/// <summary>
	/// Checks <see cref="Key" /> and keeps its error in <see cref="KeyError" />.
	/// </summary>
	private void ValidateKey() => KeyError = _keyValidator?.Invoke(Key ?? string.Empty);
	#endregion
}
