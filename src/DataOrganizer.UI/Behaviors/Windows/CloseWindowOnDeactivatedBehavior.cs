using Avalonia;
using Avalonia.Controls;
using Avalonia.Xaml.Interactivity;
using System;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;

namespace DataOrganizer.UI.Behaviors.Windows;

/// <summary>
/// Closes the associated <see cref="Window" /> when it loses focus, unless <see cref="KeepOpen" /> is set.
/// </summary>
internal sealed class CloseWindowOnDeactivatedBehavior : Behavior<Window>
{
	#region Properties
	/// <summary>
	/// When <see langword="true" />, focus loss leaves the window open.
	/// </summary>
	public bool KeepOpen
	{
		get => GetValue(KeepOpenProperty);
		set => SetValue(KeepOpenProperty, value);
	}
	#endregion

	#region Styled Properties
	/// <summary>
	/// Identifies the <see cref="KeepOpen" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<bool> KeepOpenProperty = AvaloniaProperty
		.Register<CloseWindowOnDeactivatedBehavior, bool>(name: nameof(KeepOpen));
	#endregion

	#region Data
	/// <inheritdoc cref="CompositeDisposable" />
	private readonly CompositeDisposable _subscriptions = [];
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="WindowBase.Deactivated" /> handler of <see cref="Behavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_Deactivated()
	{
		if (KeepOpen)
		{
			return;
		}

		AssociatedObject?.Close();
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void OnAttached()
	{
		base.OnAttached();

		if (AssociatedObject is not { } window)
		{
			return;
		}

		Observable
			.FromEventPattern<EventHandler, EventArgs>(
				x => window.Deactivated += x,
				x => window.Deactivated -= x)
			.Subscribe(_ => AssociatedObject_Deactivated())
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
