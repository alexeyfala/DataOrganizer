using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Xaml.Interactivity;
using System;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;

namespace DataOrganizer.UI.Behaviors.Windows;

/// <summary>
/// Starts a native resize-drag of <see cref="Window" /> towards <see cref="Edge" /> when the attached
/// control is pressed with the left mouse button.
/// </summary>
internal sealed class WindowResizeBehavior : Behavior<Control>
{
	#region Properties
	/// <summary>
	/// Window edge (or corner) the resize-drag is started towards.
	/// </summary>
	public WindowEdge Edge
	{
		get => GetValue(EdgeProperty);
		set => SetValue(EdgeProperty, value);
	}

	/// <summary>
	/// Target window to resize.
	/// </summary>
	public Window? Window
	{
		get => GetValue(WindowProperty);
		set => SetValue(WindowProperty, value);
	}
	#endregion

	#region Styled Properties
	/// <summary>
	/// Identifies the <see cref="Edge" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<WindowEdge> EdgeProperty = AvaloniaProperty
		.Register<WindowResizeBehavior, WindowEdge>(name: nameof(Edge));

	/// <summary>
	/// Identifies the <see cref="Window" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<Window?> WindowProperty = AvaloniaProperty
		.Register<WindowResizeBehavior, Window?>(name: nameof(Window));
	#endregion

	#region Data
	/// <inheritdoc cref="CompositeDisposable" />
	private readonly CompositeDisposable _subscriptions = [];
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="InputElement.PointerPressedEvent" /> handler of <see cref="Behavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_PointerPressed(PointerPressedEventArgs e)
	{
		if (AssociatedObject is null || !e.GetCurrentPoint(AssociatedObject)
			.Properties
			.IsLeftButtonPressed)
		{
			return;
		}

		Window?.BeginResizeDrag(Edge, e);
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void OnAttached()
	{
		base.OnAttached();

		AssociatedObject?
			.GetObservable(InputElement.PointerPressedEvent)
			.Subscribe(AssociatedObject_PointerPressed)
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
