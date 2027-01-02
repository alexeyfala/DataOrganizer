using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.VisualTree;
using Avalonia.Xaml.Interactivity;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.UI.Dto;
using DataOrganizer.UI.Helpers.Views;
using DataOrganizer.UI.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;

namespace DataOrganizer.UI.Behaviors;

/// <summary>
/// Highlights the objects of the hierarchy that the attached tree or list shows, and brings them into view and selects
/// them first when they are to be shown, as the signals of the view model ask.
/// </summary>
internal sealed class ExplorerItemSignalsBehavior : StyledElementBehavior<ItemsControl>
{
	#region Properties
	/// <inheritdoc cref="ITaskExceptionHandler" />
	public ITaskExceptionHandler? ExceptionHandler
	{
		get => GetValue(ExceptionHandlerProperty);
		set => SetValue(ExceptionHandlerProperty, value);
	}

	/// <summary>
	/// Objects to highlight.
	/// </summary>
	public IObservable<object>? HighlightSignal
	{
		get => GetValue(HighlightSignalProperty);
		set => SetValue(HighlightSignalProperty, value);
	}

	/// <summary>
	/// Paths from the top of the hierarchy to the objects to bring into view; the last item of a path is the object.
	/// </summary>
	public IObservable<IReadOnlyList<object>>? ScrollSignal
	{
		get => GetValue(ScrollSignalProperty);
		set => SetValue(ScrollSignalProperty, value);
	}

	/// <summary>
	/// Command that selects a shown object; its parameter is the object.
	/// </summary>
	public ICommand? SelectCommand
	{
		get => GetValue(SelectCommandProperty);
		set => SetValue(SelectCommandProperty, value);
	}

	/// <summary>
	/// Objects to bring into view, select and highlight once the window has loaded, some with their notes.
	/// </summary>
	public IObservable<ShownObject>? ShowSignal
	{
		get => GetValue(ShowSignalProperty);
		set => SetValue(ShowSignalProperty, value);
	}

	/// <summary>
	/// Clock of the wait for the window to load and of the pause before the highlight.
	/// </summary>
	public TimeProvider TimeProvider { get; set; } = TimeProvider.System;
	#endregion

	#region Styled Properties
	/// <inheritdoc cref="ExceptionHandler" />
	public static readonly StyledProperty<ITaskExceptionHandler?> ExceptionHandlerProperty = AvaloniaProperty
		.Register<ExplorerItemSignalsBehavior, ITaskExceptionHandler?>(nameof(ExceptionHandler));

	/// <inheritdoc cref="HighlightSignal" />
	public static readonly StyledProperty<IObservable<object>?> HighlightSignalProperty = AvaloniaProperty
		.Register<ExplorerItemSignalsBehavior, IObservable<object>?>(nameof(HighlightSignal));

	/// <inheritdoc cref="ScrollSignal" />
	public static readonly StyledProperty<IObservable<IReadOnlyList<object>>?> ScrollSignalProperty = AvaloniaProperty
		.Register<ExplorerItemSignalsBehavior, IObservable<IReadOnlyList<object>>?>(nameof(ScrollSignal));

	/// <inheritdoc cref="SelectCommand" />
	public static readonly StyledProperty<ICommand?> SelectCommandProperty = AvaloniaProperty
		.Register<ExplorerItemSignalsBehavior, ICommand?>(nameof(SelectCommand));

	/// <inheritdoc cref="ShowSignal" />
	public static readonly StyledProperty<IObservable<ShownObject>?> ShowSignalProperty = AvaloniaProperty
		.Register<ExplorerItemSignalsBehavior, IObservable<ShownObject>?>(nameof(ShowSignal));
	#endregion

	#region Data
	/// <summary>
	/// Time the wait for the window to load lasts at most.
	/// </summary>
	private static readonly TimeSpan LoadTimeout = TimeSpan.FromSeconds(2);

	/// <summary>
	/// Pause between the selection of a shown object and its highlight.
	/// </summary>
	private static readonly TimeSpan ShowDelay = TimeSpan.FromMilliseconds(200);

	/// <summary>
	/// Subscriptions to the signals.
	/// </summary>
	private readonly CompositeDisposable _subscriptions = [];

	/// <summary>
	/// Stops the waits of the shows once the behavior is detached; a new one at each attach.
	/// </summary>
	private CancellationTokenSource? _cancellation;
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void OnAttached()
	{
		base.OnAttached();

		_cancellation = new();

		this
			.GetObservable(HighlightSignalProperty)
			.Select(static x => x ?? Observable.Never<object>())
			.Switch()
			.Subscribe(Highlight)
			.DisposeWith(_subscriptions);

		this
			.GetObservable(ScrollSignalProperty)
			.Select(static x => x ?? Observable.Never<IReadOnlyList<object>>())
			.Switch()
			.Subscribe(Scroll)
			.DisposeWith(_subscriptions);

		this
			.GetObservable(ShowSignalProperty)
			.Select(static x => x ?? Observable.Never<ShownObject>())
			.Switch()
			.Subscribe(Show)
			.DisposeWith(_subscriptions);
	}

	/// <inheritdoc />
	protected override void OnDetaching()
	{
		// Clear, not Dispose: the next OnAttached subscribes into the same _subscriptions.
		_subscriptions.Clear();

		_cancellation?.Cancel();

		_cancellation?.Dispose();

		base.OnDetaching();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Brings the row of an item of a list or of a tree into view and returns it; <c>null</c> while it has none.
	/// </summary>
	private static TemplatedControl? BringIntoView(ItemsControl owner, object item)
	{
		owner.ScrollIntoView(item);

		// The pass builds the row, and the rows inside a folder expanded just now.
		owner.UpdateLayout();

		return owner.ContainerFromItem(item) as TemplatedControl;
	}

	/// <summary>
	/// Brings the rows of a path into view one level after another and returns the row of its last item; <c>null</c>
	/// when a row is missing.
	/// </summary>
	private static TemplatedControl? BringPathIntoView(ItemsControl items, IReadOnlyList<object> path)
	{
		// A row exists only once the row of its folder is built, so each level is laid out before the next one.
		ItemsControl owner = items;

		foreach (object folder in path.SkipLast(1))
		{
			if (BringIntoView(owner, folder) is not ItemsControl row)
			{
				return null;
			}

			owner = row;
		}

		return BringIntoView(owner, path[^1]);
	}

	/// <summary>
	/// Opens the note of the object that a row shows at a piece of it.
	/// </summary>
	private static void ShowNote(TemplatedControl row, TextPlace place)
	{
		// The first one: the row of an open folder holds the rows inside it too, after its own content.
		row
			.GetVisualDescendants()
			.OfType<NoteView>()
			.FirstOrDefault()?
			.ShowPlace(place);
	}

	/// <summary>
	/// Returns the container that shows an item, at any depth of a tree; <c>null</c> while it shows none.
	/// </summary>
	private TemplatedControl? FindContainer(object item)
	{
		return AssociatedObject switch
		{
			TreeView tree => tree.TreeContainerFromItem(item) as TemplatedControl,
			{ } items => items.ContainerFromItem(item) as TemplatedControl,
			null => null
		};
	}

	/// <summary>
	/// Highlights the container that shows an item.
	/// </summary>
	private void Highlight(object item)
	{
		if (FindContainer(item) is not { } container)
		{
			return;
		}

		BrushAnimations.StartHighlight(() => container.Background as Brush);
	}

	/// <summary>
	/// Brings the object at the end of a path into view.
	/// </summary>
	private void Scroll(IReadOnlyList<object> path)
	{
		if (AssociatedObject is not { } items || path is [])
		{
			return;
		}

		_ = BringPathIntoView(items, path);
	}

	/// <summary>
	/// Starts <see cref="ShowAsync" /> for an object and hands its task to <see cref="ExceptionHandler" />.
	/// </summary>
	private void Show(ShownObject shown)
	{
		Task show = ShowAsync(shown, _cancellation!.Token);

		// Without a handler the show still runs, only its failure goes unobserved.
		ExceptionHandler?.Watch(show);
	}

	/// <summary>
	/// Brings an object into view, selects it, opens its note if asked to and highlights the object, once the window has loaded.
	/// </summary>
	private async Task ShowAsync(ShownObject shown, CancellationToken token)
	{
		IReadOnlyList<object> path = shown.Path;

		// The window is found by the logical tree, as the list joins the visual tree only once the window is shown.
		if (AssociatedObject is not { } items
			|| path is []
			|| items.FindLogicalAncestorOfType<TopLevel>() is not { } topLevel)
		{
			return;
		}

		// A selection made before the window has loaded would not be saved.
		bool isLoaded = await WaitUntilLoadedAsync(
			topLevel,
			token).ConfigureAwait(true);

		if (!isLoaded)
		{
			return;
		}

		// A tree keeps the selection of a row only while the row is built.
		TemplatedControl? container = BringPathIntoView(items, path);

		SelectCommand?.Execute(path[^1]);

		if (container is null)
		{
			return;
		}

		if (shown.NotePlace is { } notePlace)
		{
			ShowNote(container, notePlace);
		}

		await Task
			.Delay(
				ShowDelay,
				TimeProvider,
				token)
			.ConfigureAwait(true);

		await BrushAnimations.ApplyHighlightAnimationAsync(
			() => container.Background as Brush,
			token).ConfigureAwait(false);
	}

	/// <summary>
	/// Waits until <paramref name="topLevel" /> has loaded, at most <see cref="LoadTimeout" />; <c>false</c> when it has
	/// not loaded in time.
	/// </summary>
	private async Task<bool> WaitUntilLoadedAsync(TopLevel topLevel, CancellationToken token)
	{
		if (topLevel.IsLoaded)
		{
			return true;
		}

		TaskCompletionSource loaded = new();

		// Disposed after the wait, back on the UI thread, which owns the events of the window.
		using IDisposable subscription = Observable
			.FromEventPattern<RoutedEventArgs>(
				x => topLevel.Loaded += x,
				x => topLevel.Loaded -= x)
			.Subscribe(_ => loaded.TrySetResult());

		// The show goes on as a job of its own, not inside the event of the window.
		await loaded
			.Task
			.WaitAsync(
				LoadTimeout,
				TimeProvider,
				token)
			.ConfigureAwait(ConfigureAwaitOptions.ContinueOnCapturedContext | ConfigureAwaitOptions.ForceYielding | ConfigureAwaitOptions.SuppressThrowing);

		token.ThrowIfCancellationRequested();

		return loaded
			.Task
			.IsCompleted;
	}
	#endregion
}
