using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;

namespace DataOrganizer.UI.Behaviors.Input;

/// <summary>
/// Closes the associated <see cref="Popup" /> once the pointer has left it and its window, while the window is inactive:
/// a click in another program does not dismiss a popup that has opened over an inactive window.
/// </summary>
internal sealed class ClosePopupOnPointerLeaveBehavior : Behavior<Popup>
{
	#region Properties
	/// <summary>
	/// When <see langword="true" />, the popup stays open without the pointer.
	/// </summary>
	public bool KeepOpen
	{
		get => GetValue(KeepOpenProperty);
		set => SetValue(KeepOpenProperty, value);
	}

	/// <summary>
	/// Runs a tick at an interval until the tick returns <c>false</c>, <see cref="DispatcherTimer.Run" /> by default;
	/// disposing the result stops it.
	/// </summary>
	internal Func<Func<bool>, TimeSpan, IDisposable> RunTimer { get; set; } =
		static (tick, interval) => DispatcherTimer.Run(tick, interval);
	#endregion

	#region Styled Properties
	/// <summary>
	/// Identifies the <see cref="KeepOpen" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<bool> KeepOpenProperty = AvaloniaProperty
		.Register<ClosePopupOnPointerLeaveBehavior, bool>(name: nameof(KeepOpen));
	#endregion

	#region Data
	/// <summary>
	/// Time without the pointer after which the popup closes.
	/// </summary>
	private static readonly TimeSpan LeaveTime = TimeSpan.FromMilliseconds(500.0);

	/// <summary>
	/// Subscriptions to the pointer of the top levels while the popup is open.
	/// </summary>
	private readonly CompositeDisposable _pointerSubscriptions = [];

	/// <summary>
	/// Subscriptions to the associated popup while the behavior is attached.
	/// </summary>
	private readonly CompositeDisposable _subscriptions = [];

	/// <summary>
	/// Stops the wait that the last leave of the pointer has started.
	/// </summary>
	private IDisposable? _timer;

	/// <summary>
	/// Where the pointer keeps the open popup: its own top level, those of the popups around it and the window.
	/// </summary>
	private TopLevel[] _topLevels = [];
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="Popup.Closed" /> handler of <see cref="Behavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_Closed() => StopListening();

	/// <summary>
	/// <see cref="Popup.Opened" /> handler of <see cref="Behavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_Opened() => StartListening();

	/// <summary>
	/// <see cref="InputElement.PointerExited" /> handler of each of the top levels.
	/// </summary>
	private void TopLevel_PointerExited(PointerEventArgs e)
	{
		_timer?.Dispose();

		_timer = RunTimer(CloseUnlessHeld, LeaveTime);
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void OnAttached()
	{
		base.OnAttached();

		if (AssociatedObject is not { } popup)
		{
			return;
		}

		Observable
			.FromEventPattern<EventHandler, EventArgs>(
				x => popup.Opened += x,
				x => popup.Opened -= x)
			.Subscribe(_ => AssociatedObject_Opened())
			.DisposeWith(_subscriptions);

		Observable
			.FromEventPattern<EventHandler<EventArgs>, EventArgs>(
				x => popup.Closed += x,
				x => popup.Closed -= x)
			.Subscribe(_ => AssociatedObject_Closed())
			.DisposeWith(_subscriptions);
	}

	/// <inheritdoc />
	protected override void OnDetaching()
	{
		base.OnDetaching();

		StopListening();

		// Clear, not Dispose: the next OnAttached subscribes into the same _subscriptions.
		_subscriptions.Clear();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the top level of an open popup, those of the popups around it and the window.
	/// </summary>
	private static IEnumerable<TopLevel> GetTopLevels(Popup popup)
	{
		TopLevel? topLevel = TopLevel.GetTopLevel(popup.Child);

		while (topLevel is not null)
		{
			yield return topLevel;

			topLevel = (topLevel as PopupRoot)?.ParentTopLevel;
		}
	}

	/// <summary>
	/// Closes the popup unless something holds it open; returns <c>false</c> when there is nothing left to wait for.
	/// </summary>
	private bool CloseUnlessHeld()
	{
		// The pointer has come back or gone from the window to the popup: its next leave starts another wait.
		if (AssociatedObject is not { } popup || _topLevels.Any(static x => x.IsPointerOver))
		{
			return false;
		}

		if (KeepOpen
			|| popup.OpenedPopups.Count > 0
			|| _topLevels.OfType<Window>().Any(static x => x.IsActive))
		{
			return true;
		}

		popup.Close();

		return false;
	}

	/// <summary>
	/// Listens to the pointer while the popup is open, unless the popup has no light dismiss and is to stay.
	/// </summary>
	private void StartListening()
	{
		if (AssociatedObject is not { IsLightDismissEnabled: true } popup)
		{
			return;
		}

		_topLevels = [.. GetTopLevels(popup)];

		foreach (TopLevel topLevel in _topLevels)
		{
			topLevel
				.GetObservable(InputElement.PointerExitedEvent)
				.Subscribe(TopLevel_PointerExited)
				.DisposeWith(_pointerSubscriptions);
		}
	}

	/// <summary>
	/// Stops listening to the pointer and drops the wait.
	/// </summary>
	private void StopListening()
	{
		_timer?.Dispose();

		_timer = null;

		_pointerSubscriptions.Clear();

		_topLevels = [];
	}
	#endregion
}
