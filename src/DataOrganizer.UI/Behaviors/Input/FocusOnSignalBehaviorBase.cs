using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;
using System;
using System.Reactive;
using System.Reactive.Linq;

namespace DataOrganizer.UI.Behaviors.Input;

/// <summary>
/// Gives the keyboard focus to the associated element at each <see cref="Signal" />; an element out of sight takes it once it
/// is shown.
/// </summary>
internal abstract class FocusOnSignalBehaviorBase : StyledElementBehavior<Control>
{
	#region Properties
	/// <summary>
	/// Emits each time the element has to take the focus.
	/// </summary>
	public IObservable<Unit>? Signal
	{
		get => GetValue(SignalProperty);
		set => SetValue(SignalProperty, value);
	}
	#endregion

	#region Styled Properties
	/// <summary>
	/// Identifies the <see cref="Signal" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<IObservable<Unit>?> SignalProperty = AvaloniaProperty
		.Register<FocusOnSignalBehaviorBase, IObservable<Unit>?>(name: nameof(Signal));
	#endregion

	#region Data
	/// <summary>
	/// <c>True</c> from a signal until the element takes the focus.
	/// </summary>
	private bool _isFocusPending;
	#endregion

	#region Constructors
	/// <summary>
	/// Follows <see cref="Signal" />.
	/// </summary>
	protected FocusOnSignalBehaviorBase()
	{
		this
			.GetObservable(SignalProperty)
			.Select(static x => x ?? Observable.Never<Unit>())
			.Switch()
			.Subscribe(_ => Signal_OnNext());
	}
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="Signal" /> <see cref="IObserver{T}.OnNext" /> handler.
	/// </summary>
	private void Signal_OnNext()
	{
		_isFocusPending = true;

		ScheduleFocus();
	}
	#endregion

	#region Methods
	/// <summary>
	/// Moves the keyboard focus to <paramref name="element" />.
	/// </summary>
	protected abstract void Focus(Control element);

	/// <inheritdoc />
	protected override void OnLoaded()
	{
		base.OnLoaded();

		ScheduleFocus();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Moves the keyboard focus to the element that is shown.
	/// </summary>
	private void FocusShown()
	{
		if (!_isFocusPending || AssociatedObject is not { } element)
		{
			return;
		}

		_isFocusPending = false;

		Focus(element);
	}

	/// <summary>
	/// Moves the focus after the tabs have moved it to their header.
	/// </summary>
	private void ScheduleFocus() => Dispatcher.UIThread.Post(FocusShown, DispatcherPriority.Loaded);
	#endregion
}
