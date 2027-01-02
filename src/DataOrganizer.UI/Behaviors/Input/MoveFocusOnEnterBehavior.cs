using Avalonia;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Xaml.Interactivity;
using System;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;

namespace DataOrganizer.UI.Behaviors.Input;

/// <summary>
/// Moves the focus from the attached <see cref="InputElement" /> to <see cref="Target" />
/// when <see cref="Key.Enter" /> is pressed, so the key does not reach the default button.
/// </summary>
internal sealed class MoveFocusOnEnterBehavior : Behavior<InputElement>
{
	#region Properties
	/// <summary>
	/// When <see langword="false" />, Enter is left to the default handling.
	/// </summary>
	public bool IsMoveAllowed
	{
		get => GetValue(IsMoveAllowedProperty);
		set => SetValue(IsMoveAllowedProperty, value);
	}

	/// <summary>
	/// Control the focus is moved to; a hidden or disabled one is left alone.
	/// </summary>
	public InputElement? Target
	{
		get => GetValue(TargetProperty);
		set => SetValue(TargetProperty, value);
	}
	#endregion

	#region Styled Properties
	/// <summary>
	/// Identifies the <see cref="IsMoveAllowed" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<bool> IsMoveAllowedProperty = AvaloniaProperty
		.Register<MoveFocusOnEnterBehavior, bool>(name: nameof(IsMoveAllowed));

	/// <summary>
	/// Identifies the <see cref="Target" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<InputElement?> TargetProperty = AvaloniaProperty
		.Register<MoveFocusOnEnterBehavior, InputElement?>(name: nameof(Target));
	#endregion

	#region Data
	/// <inheritdoc cref="CompositeDisposable" />
	private readonly CompositeDisposable _subscriptions = [];
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="InputElement.KeyDownEvent" /> handler of <see cref="Behavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_KeyDown(KeyEventArgs e)
	{
		if (e.Key != Key.Enter
			|| !IsMoveAllowed
			|| Target is not { IsVisible: true, IsEffectivelyEnabled: true } target)
		{
			return;
		}

		target.Focus(NavigationMethod.Tab);

		e.Handled = true;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void OnAttached()
	{
		base.OnAttached();

		AssociatedObject?
			.GetObservable(InputElement.KeyDownEvent)
			.Subscribe(AssociatedObject_KeyDown)
			.DisposeWith(_subscriptions);
	}

	/// <inheritdoc />
	protected override void OnDetaching()
	{
		base.OnDetaching();

		// Clear, not Dispose: the next OnAttached subscribes into the same _subscriptions.
		_subscriptions.Clear();
	}
	#endregion
}
