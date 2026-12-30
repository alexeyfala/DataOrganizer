using Avalonia;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;
using DataOrganizer.UI.Views;
using System;
using System.Reactive;
using System.Reactive.Linq;

namespace DataOrganizer.UI.Behaviors.Input;

/// <summary>
/// Gives the keyboard focus to the text of the associated <see cref="DocumentEditorView" />, in its active half, at each
/// <see cref="Signal" />; a view out of sight takes it once it is shown.
/// </summary>
internal sealed class FocusDocumentOnSignalBehavior : StyledElementBehavior<DocumentEditorView>
{
	#region Properties
	/// <summary>
	/// Emits each time the text has to take the focus.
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
		.Register<FocusDocumentOnSignalBehavior, IObservable<Unit>?>(name: nameof(Signal));
	#endregion

	#region Data
	/// <summary>
	/// <c>True</c> from a signal until the text takes the focus.
	/// </summary>
	private bool _isFocusPending;
	#endregion

	#region Constructors
	/// <summary>
	/// Follows <see cref="Signal" />.
	/// </summary>
	public FocusDocumentOnSignalBehavior()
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
	/// <inheritdoc />
	protected override void OnLoaded()
	{
		base.OnLoaded();

		ScheduleFocus();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Moves the keyboard focus to the text of the view that is shown.
	/// </summary>
	private void FocusShownText()
	{
		if (!_isFocusPending || AssociatedObject is not { } view)
		{
			return;
		}

		_isFocusPending = false;

		view.FocusText();
	}

	/// <summary>
	/// Moves the focus after the tabs have moved it to their header.
	/// </summary>
	private void ScheduleFocus() => Dispatcher.UIThread.Post(FocusShownText, DispatcherPriority.Loaded);
	#endregion
}
