using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Xaml.Interactivity;
using System;

namespace DataOrganizer.UI.Behaviors.Input;

/// <summary>
/// Shows <see cref="Error" /> as the error of the attached control, which its theme draws under it.
/// </summary>
internal sealed class InputErrorBehavior : Behavior<Control>
{
	#region Properties
	/// <summary>
	/// Text of the error; <c>null</c> for none.
	/// </summary>
	public string? Error
	{
		get => GetValue(ErrorProperty);
		set => SetValue(ErrorProperty, value);
	}
	#endregion

	#region Styled Properties
	/// <summary>
	/// Identifies the <see cref="Error" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<string?> ErrorProperty = AvaloniaProperty
		.Register<InputErrorBehavior, string?>(name: nameof(Error));
	#endregion

	#region Constructors
	/// <summary>
	/// Follows <see cref="Error" /> to show it on the attached control.
	/// </summary>
	public InputErrorBehavior()
	{
		this
			.GetObservable(ErrorProperty)
			.Subscribe(ErrorProperty_Changed);
	}
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="ErrorProperty" /> changed handler.
	/// </summary>
	private void ErrorProperty_Changed(string? value) => ShowError();
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void OnAttached()
	{
		base.OnAttached();

		ShowError();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Puts <see cref="Error" /> on the attached control.
	/// </summary>
	private void ShowError()
	{
		if (AssociatedObject is not { } control)
		{
			return;
		}

		DataValidationErrors.SetError(control, Error is { } error
			? new DataValidationException(error)
			: null);
	}
	#endregion
}
