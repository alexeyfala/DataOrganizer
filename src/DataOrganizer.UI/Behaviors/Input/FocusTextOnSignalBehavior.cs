using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;
using System;
using System.Reactive;
using System.Reactive.Linq;

namespace DataOrganizer.UI.Behaviors.Input;

/// <summary>
/// Gives the keyboard focus to the associated <see cref="TextBox" /> and selects its text at each <see cref="Signal" />.
/// </summary>
internal sealed class FocusTextOnSignalBehavior : StyledElementBehavior<TextBox>
{
	#region Properties
	/// <summary>
	/// Emits each time the box has to take the focus.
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
		.Register<FocusTextOnSignalBehavior, IObservable<Unit>?>(name: nameof(Signal));
	#endregion

	#region Constructors
	/// <summary>
	/// Follows <see cref="Signal" />.
	/// </summary>
	public FocusTextOnSignalBehavior()
	{
		// Posted, as a box shown along with the signal can take the focus only once it is laid out.
		this
			.GetObservable(SignalProperty)
			.Select(static x => x ?? Observable.Never<Unit>())
			.Switch()
			.Subscribe(_ => Dispatcher.UIThread.Post(FocusText, DispatcherPriority.Loaded));
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Moves the keyboard focus to the box and selects its text.
	/// </summary>
	private void FocusText()
	{
		if (AssociatedObject is not { } textBox)
		{
			return;
		}

		textBox.Focus();

		textBox.SelectAll();
	}
	#endregion
}
