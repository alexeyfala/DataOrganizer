using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;
using System;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;

namespace DataOrganizer.UI.Behaviors.Windows;

/// <summary>
/// Closes <see cref="Window" /> after the attached <see cref="Button" /> has been clicked.
/// </summary>
internal sealed class CloseWindowOnClickBehavior : Behavior<Button>
{
	#region Properties
	/// <summary>
	/// When <see langword="true" />, the click leaves the window open.
	/// </summary>
	public bool KeepOpen
	{
		get => GetValue(KeepOpenProperty);
		set => SetValue(KeepOpenProperty, value);
	}

	/// <summary>
	/// Target window to close on click.
	/// </summary>
	public Window? Window
	{
		get => GetValue(WindowProperty);
		set => SetValue(WindowProperty, value);
	}
	#endregion

	#region Styled Properties
	/// <summary>
	/// Identifies the <see cref="KeepOpen" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<bool> KeepOpenProperty = AvaloniaProperty
		.Register<CloseWindowOnClickBehavior, bool>(name: nameof(KeepOpen));

	/// <summary>
	/// Identifies the <see cref="Window" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<Window?> WindowProperty = AvaloniaProperty
		.Register<CloseWindowOnClickBehavior, Window?>(name: nameof(Window));
	#endregion

	#region Data
	/// <inheritdoc cref="CompositeDisposable" />
	private readonly CompositeDisposable _subscriptions = [];
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="Button.ClickEvent" /> handler of <see cref="Behavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_Click(RoutedEventArgs e)
	{
		if (KeepOpen || Window is not { } window)
		{
			return;
		}

		// Defer to the next dispatcher pass so Button.Command has already run.
		Dispatcher
			.UIThread
			.Post(window.Close);
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void OnAttached()
	{
		base.OnAttached();

		AssociatedObject?
			.GetObservable(Button.ClickEvent)
			.Subscribe(AssociatedObject_Click)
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
