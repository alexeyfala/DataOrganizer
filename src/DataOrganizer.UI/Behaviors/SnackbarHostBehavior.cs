using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Xaml.Interactivity;
using DataOrganizer.UI.Interfaces;
using Material.Styles.Controls;
using System;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;

namespace DataOrganizer.UI.Behaviors;

/// <summary>
/// Hands the associated <see cref="SnackbarHost" /> over to <see cref="Presenter" /> while it is on the screen.
/// </summary>
internal sealed class SnackbarHostBehavior : Behavior<SnackbarHost>
{
	#region Properties
	/// <inheritdoc cref="ISnackbarPresenter" />
	public ISnackbarPresenter? Presenter
	{
		get => GetValue(PresenterProperty);
		set => SetValue(PresenterProperty, value);
	}
	#endregion

	#region Styled Properties
	/// <summary>
	/// Identifies the <see cref="Presenter" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<ISnackbarPresenter?> PresenterProperty = AvaloniaProperty
		.Register<SnackbarHostBehavior, ISnackbarPresenter?>(name: nameof(Presenter));
	#endregion

	#region Data
	/// <inheritdoc cref="CompositeDisposable" />
	private readonly CompositeDisposable _subscriptions = [];
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="Control.Loaded" /> handler of <see cref="Behavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_Loaded(RoutedEventArgs e)
	{
		if (AssociatedObject is not { } host)
		{
			return;
		}

		Presenter?.AttachHost(host);
	}

	/// <summary>
	/// <see cref="Control.Unloaded" /> handler of <see cref="Behavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_Unloaded(RoutedEventArgs e)
	{
		if (AssociatedObject is not { } host)
		{
			return;
		}

		Presenter?.DetachHost(host);
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void OnAttached()
	{
		base.OnAttached();

		if (AssociatedObject is not { } host)
		{
			return;
		}

		host
			.GetObservable(Control.LoadedEvent)
			.Subscribe(AssociatedObject_Loaded)
			.DisposeWith(_subscriptions);

		host
			.GetObservable(Control.UnloadedEvent)
			.Subscribe(AssociatedObject_Unloaded)
			.DisposeWith(_subscriptions);

		// The host of a window that is already on the screen has no Loaded event left to raise.
		if (!host.IsLoaded)
		{
			return;
		}

		Presenter?.AttachHost(host);
	}

	/// <inheritdoc />
	protected override void OnDetaching()
	{
		base.OnDetaching();

		// Clear, not Dispose: the next OnAttached subscribes into the same _subscriptions.
		_subscriptions.Clear();

		if (AssociatedObject is not { } host)
		{
			return;
		}

		Presenter?.DetachHost(host);
	}
	#endregion
}
