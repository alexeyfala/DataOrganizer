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
	/// Tracked position, <c>null</c> until the first one is tracked.
	/// </summary>
	private PixelPoint? _position;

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

		// A window may report its new position and size before its new state, so the state is read one dispatcher turn later.
		AvaloniaSynchronizationContext context = new(Dispatcher.UIThread, DispatcherPriority.Background);

		Observable
			.FromEventPattern<PixelPointEventArgs>(x => window.PositionChanged += x, x => window.PositionChanged -= x)
			.Select(static x => x.EventArgs.Point)
			.Where(x => WindowPlacementHelper.IsOnScreen(window, x))
			.ObserveOn(context)
			.Where(_ => window.WindowState == WindowState.Normal)
			.Subscribe(x => _position = x);

		if (!isSizeTracked)
		{
			return;
		}

		Observable
			.FromEventPattern<WindowResizedEventArgs>(x => window.Resized += x, x => window.Resized -= x)
			.Select(static x => x.EventArgs.ClientSize)
			.Where(static x => x.Width > default(double) && x.Height > default(double))
			.ObserveOn(context)
			.Where(_ => window.WindowState == WindowState.Normal)
			.Subscribe(x => _size = x);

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

	#region Methods
	/// <summary>
	/// Starts tracking the placement of the window.
	/// </summary>
	/// <param name="window">Window to track.</param>
	/// <param name="sizeTracked"><c>False</c> for a window of a fixed size.</param>
	public static WindowPlacementTracker Attach(Window window, bool sizeTracked = true) => new(window, sizeTracked);
	#endregion
}
