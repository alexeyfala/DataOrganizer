using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using DataOrganizer.Infrastructure.Settings.Enums;
using DataOrganizer.UI.Helpers.Views;
using System;
using System.Reactive.Linq;

namespace DataOrganizer.UI.Windows;

/// <summary>
/// Keeps the position and the size a window had in the <see cref="WindowState.Normal" /> state,
/// so they stay valid while the window is minimized or maximized.
/// </summary>
internal sealed class WindowPlacementTracker
{
	#region Properties
	/// <summary>
	/// Position of the window in the <see cref="WindowState.Normal" /> state.
	/// </summary>
	public PixelPoint Position => _position ?? _window.Position;

	/// <summary>
	/// State of the window as the settings store it, where a minimized window is reported as a normal one.
	/// </summary>
	public WindowShowState ShowState => _window.WindowState == WindowState.Minimized
		? WindowShowState.Normal
		: (WindowShowState)_window.WindowState;

	/// <summary>
	/// Size of the window in the <see cref="WindowState.Normal" /> state, in whole pixels as the settings store it.
	/// </summary>
	/// <remarks>
	/// A window in the normal state carries the wanted size itself, the tracked one answers for the other states.
	/// </remarks>
	public System.Drawing.Size Size
	{
		get
		{
			Size size = _window.WindowState == WindowState.Normal || _size is null
				? new(_window.Width, _window.Height)
				: _size.Value;

			return new((int)size.Width, (int)size.Height);
		}
	}
	#endregion

	#region Data
	/// <inheritdoc cref="Window" />
	private readonly Window _window;

	/// <summary>
	/// <c>True</c> while a reported position or size waits for the state of the window.
	/// </summary>
	private bool _isPlacementPending;

	/// <summary>
	/// Position on a screen reported by the last move, <c>null</c> until the first one.
	/// </summary>
	private PixelPoint? _movedPosition;

	/// <summary>
	/// Tracked position, <c>null</c> until the first one is tracked.
	/// </summary>
	private PixelPoint? _position;

	/// <summary>
	/// Size reported by the last resize, <c>null</c> until the first one.
	/// </summary>
	private Size? _resizedSize;

	/// <summary>
	/// Tracked size, <c>null</c> until the first one is tracked.
	/// </summary>
	private Size? _size;
	#endregion

	#region Constructors
	/// <summary>
	/// Follows the moves of the window, and its resizes unless its size is fixed.
	/// </summary>
	private WindowPlacementTracker(Window window, bool isSizeTracked)
	{
		_window = window;

		window.PositionChanged += Window_PositionChanged;

		if (!isSizeTracked)
		{
			return;
		}

		window.Resized += Window_Resized;

		// A window opened maximized has left the normal state by the time its first placement is read, so the placement is
		// taken as it leaves that state. A shown window may have the one of a maximized window by then.
		window
			.GetObservable(Window.WindowStateProperty)
			.Where(x => x != WindowState.Normal && !window.IsVisible)
			.Subscribe(_ =>
			{
				_position = window.Position;

				_size = new(window.Width, window.Height);
			});
	}
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="WindowBase.PositionChanged" /> event handler.
	/// </summary>
	private void Window_PositionChanged(object? sender, PixelPointEventArgs e)
	{
		if (!WindowPlacementHelper.IsOnScreen(_window, e.Point))
		{
			return;
		}

		_movedPosition = e.Point;

		TrackPlacementLater();
	}

	/// <summary>
	/// <see cref="WindowBase.Resized" /> event handler.
	/// </summary>
	private void Window_Resized(object? sender, WindowResizedEventArgs e)
	{
		if (e.ClientSize.Width <= default(double) || e.ClientSize.Height <= default(double))
		{
			return;
		}

		_resizedSize = e.ClientSize;

		TrackPlacementLater();
	}
	#endregion

	#region Methods
	/// <summary>
	/// Starts tracking the placement of the window.
	/// </summary>
	/// <param name="window">Window to track.</param>
	/// <param name="sizeTracked"><c>False</c> for a window of a fixed size.</param>
	public static WindowPlacementTracker Attach(Window window, bool sizeTracked = true) => new(window, sizeTracked);
	#endregion

	#region Helpers
	/// <summary>
	/// Tracks the last reported position and size once the state of the window has settled; the window may be closed by then.
	/// </summary>
	private void TrackPlacement()
	{
		_isPlacementPending = false;

		if (_window.WindowState != WindowState.Normal)
		{
			return;
		}

		_position = _movedPosition;

		_size = _resizedSize;
	}

	/// <summary>
	/// Puts the tracking off by one dispatcher turn, as a window may report its new position and size before its new state.
	/// </summary>
	private void TrackPlacementLater()
	{
		if (_isPlacementPending)
		{
			return;
		}

		_isPlacementPending = true;

		Dispatcher
			.UIThread
			.Post(TrackPlacement, DispatcherPriority.Background);
	}
	#endregion
}
