using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avalonia.Xaml.Interactivity;
using CommunityToolkit.Mvvm.Input;
using DataOrganizer.Documents.DatasetRecords.Dto;
using DataOrganizer.Documents.DatasetRecords.Helpers;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.UI.Extensions.Views;
using System;
using System.Linq;
using System.Reactive.Disposables;
using System.Reactive.Linq;

namespace DataOrganizer.UI.Behaviors;

/// <summary>
/// Keeps the place of the records in the associated <see cref="ScrollViewer" />: once enabled, brings back
/// <see cref="ViewState" /> and then reports the record at the top after each scroll; also scrolls to either edge, by its
/// commands and by Home and End, and to each record of <see cref="ScrollToRecordSignal" />.
/// </summary>
internal sealed class DatasetScrollBehavior : StyledElementBehavior<ScrollViewer>
{
	#region Properties
	/// <summary>
	/// Records to bring into view, at the root of the list or in a group at any depth.
	/// </summary>
	public IObservable<DatasetRecordBase>? ScrollToRecordSignal
	{
		get => GetValue(ScrollToRecordSignalProperty);
		set => SetValue(ScrollToRecordSignalProperty, value);
	}

	/// <summary>
	/// Clock of the pause after a scroll.
	/// </summary>
	public TimeProvider TimeProvider { get; set; } = TimeProvider.System;

	/// <summary>
	/// The record at the top of the list and how far the list is scrolled into it.
	/// </summary>
	public DatasetEditorState? ViewState
	{
		get => GetValue(ViewStateProperty);
		set => SetValue(ViewStateProperty, value);
	}
	#endregion

	#region Styled Properties
	/// <summary>
	/// Identifies the <see cref="ScrollToRecordSignal" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<IObservable<DatasetRecordBase>?> ScrollToRecordSignalProperty = AvaloniaProperty
		.Register<DatasetScrollBehavior, IObservable<DatasetRecordBase>?>(name: nameof(ScrollToRecordSignal));

	/// <summary>
	/// Identifies the <see cref="ViewState" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<DatasetEditorState?> ViewStateProperty = AvaloniaProperty
		.Register<DatasetScrollBehavior, DatasetEditorState?>(name: nameof(ViewState));
	#endregion

	#region Commands
	/// <summary>
	/// Scrolls the list to the end.
	/// </summary>
	public RelayCommand ScrollToEndCommand { get; }

	/// <summary>
	/// Scrolls the list to the top.
	/// </summary>
	public RelayCommand ScrollToTopCommand { get; }
	#endregion

	#region Data
	/// <summary>
	/// Number of the moves at most that bring the record of <see cref="ViewState" /> to its place.
	/// </summary>
	private const int MaxPlacePasses = 4;

	/// <summary>
	/// Subscription that scrolls the list again as it grows, until the record of the last
	/// <see cref="ScrollToRecordSignal" /> is in view.
	/// </summary>
	private readonly SerialDisposable _revealSubscription = new();

	/// <summary>
	/// Subscription to <see cref="ScrollViewer.ScrollChanged" /> while the list is shown.
	/// </summary>
	private readonly SerialDisposable _scrollSubscription = new();

	/// <summary>
	/// <c>True</c> once the behavior has brought back <see cref="ViewState" />.
	/// </summary>
	private bool _isStarted;
	#endregion

	#region Constructors
	/// <summary>
	/// Makes the behavior disabled by default.
	/// </summary>
	static DatasetScrollBehavior()
	{
		// Nothing starts before the binding tells that the records are read.
		IsEnabledProperty.OverrideDefaultValue<DatasetScrollBehavior>(false);
	}

	/// <summary>
	/// Creates the scroll commands and follows <see cref="StyledElementBehavior.IsEnabledProperty" /> and
	/// <see cref="ScrollToRecordSignal" />.
	/// </summary>
	public DatasetScrollBehavior()
	{
		ScrollToEndCommand = new(() => AssociatedObject?.ScrollToEnd());

		ScrollToTopCommand = new(() => AssociatedObject?.ScrollToHome());

		this
			.GetObservable(IsEnabledProperty)
			.Subscribe(IsEnabledProperty_Changed);

		this
			.GetObservable(ScrollToRecordSignalProperty)
			.Select(static x => x ?? Observable.Never<DatasetRecordBase>())
			.Switch()
			.Subscribe(ScrollToRecordSignal_OnNext);
	}
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="InputElement.KeyDownEvent" /> handler of <see cref="StyledElementBehavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_KeyDown(object? sender, KeyEventArgs e)
	{
		// The scroll viewer itself handles only the page keys.
		RelayCommand? command = e.Key switch
		{
			Key.Home => ScrollToTopCommand,
			Key.End => ScrollToEndCommand,
			_ => null
		};

		if (command is null)
		{
			return;
		}

		command.Execute(null);

		e.Handled = true;
	}

	/// <summary>
	/// <see cref="StyledElementBehavior.IsEnabledProperty" /> changed handler.
	/// </summary>
	private void IsEnabledProperty_Changed(bool value)
	{
		if (!value)
		{
			_revealSubscription.Disposable = null;

			return;
		}

		TryStart();
	}

	/// <summary>
	/// <see cref="ScrollToRecordSignal" /> <see cref="IObserver{T}.OnNext" /> handler.
	/// </summary>
	private void ScrollToRecordSignal_OnNext(DatasetRecordBase record)
	{
		_revealSubscription.Disposable = null;

		if (!IsEnabled
			|| AssociatedObject is not { Content: ItemsControl list } scrollViewer
			|| DatasetRecordTree.FindTopRecord(list.Items.OfType<DatasetRecordBase>(), record) is not { } top)
		{
			return;
		}

		// The list lays out the record added just now.
		scrollViewer.UpdateLayout();

		if (list.ContainerFromItem(top) is null)
		{
			list.ScrollIntoView(top);
		}

		if (Settle(scrollViewer, () => FindRevealError(scrollViewer, list, record)))
		{
			return;
		}

		// A group that the record has been added to grows by an animation, and until then the list cannot scroll as far as
		// the record: it is scrolled again at each change.
		_revealSubscription.Disposable = Observable
			.FromEventPattern<EventHandler<ScrollChangedEventArgs>, ScrollChangedEventArgs>(
				x => scrollViewer.ScrollChanged += x,
				x => scrollViewer.ScrollChanged -= x)
			.Subscribe(_ => FollowRecord(scrollViewer, list, record));
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void OnAttached()
	{
		base.OnAttached();

		AssociatedObject?.AddHandler(InputElement.KeyDownEvent, AssociatedObject_KeyDown);
	}

	/// <inheritdoc />
	protected override void OnAttachedToVisualTree()
	{
		base.OnAttachedToVisualTree();

		if (!_isStarted)
		{
			return;
		}

		SubscribeToScrollChanged();
	}

	/// <inheritdoc />
	protected override void OnDetachedFromVisualTree()
	{
		_revealSubscription.Disposable = null;

		_scrollSubscription.Disposable = null;

		base.OnDetachedFromVisualTree();
	}

	/// <inheritdoc />
	protected override void OnDetaching()
	{
		_revealSubscription.Disposable = null;

		_scrollSubscription.Disposable = null;

		AssociatedObject?.RemoveHandler(InputElement.KeyDownEvent, AssociatedObject_KeyDown);

		base.OnDetaching();
	}

	/// <inheritdoc />
	protected override void OnLoaded()
	{
		base.OnLoaded();

		TryStart();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Brings the record of <paramref name="state" /> to the top of <paramref name="scrollViewer" />, scrolled as far into
	/// it as it was, or from its start if it is no longer that high; a list that cannot build the record, such as a hidden
	/// one, stays where it is.
	/// </summary>
	private static void BringBack(ScrollViewer scrollViewer, ItemsControl list, DatasetEditorState state)
	{
		int index = state.TopRecordIndex;

		double? FindError()
		{
			if (list.ContainerFromIndex(index) is null)
			{
				list.ScrollIntoView(index);
			}

			if (list.ContainerFromIndex(index) is not { } container || container.TranslatePoint(default, scrollViewer) is not { } top)
			{
				return null;
			}

			// A record that has become shorter than the offset into it, as a group collapsed since, would be out of view.
			double withinRecordOffset = state.WithinRecordOffset < container.Bounds.Height
				? state.WithinRecordOffset
				: 0.0;

			// Near the end a move can fall short, as the list corrects its estimated end; a record too near the end never
			// comes up to its place, and the passes run out.
			return top.Y + withinRecordOffset;
		}

		_ = Settle(scrollViewer, FindError);
	}

	/// <summary>
	/// Finds the view of <paramref name="record" /> that <paramref name="list" /> has built, at its root or in a group at any
	/// depth; <c>null</c> while there is none.
	/// </summary>
	private static Control? FindRecordView(ItemsControl list, DatasetRecordBase record)
	{
		if (DatasetRecordTree.FindTopRecord(list.Items.OfType<DatasetRecordBase>(), record) is not { } top
			|| list.ContainerFromItem(top) is not { } container)
		{
			return null;
		}

		// The records of a group are in a list of their own inside the view of the group.
		return ReferenceEquals(top, record)
			? container
			: container
				.GetVisualDescendants()
				.OfType<ItemsControl>()
				.Select(x => x.ContainerFromItem(record))
				.FirstOrDefault(static x => x is not null);
	}

	/// <summary>
	/// Returns how far <paramref name="scrollViewer" /> has to scroll to show <paramref name="record" />: a record above the
	/// list or higher than it from its start at the top, one below the list with its end at the bottom, one in view not at
	/// all; <c>null</c> while the list has not built the record.
	/// </summary>
	private static double? FindRevealError(ScrollViewer scrollViewer, ItemsControl list, DatasetRecordBase record)
	{
		if (FindRecordView(list, record) is not { } view || view.TranslatePoint(default, scrollViewer) is not { } point)
		{
			return null;
		}

		double height = view
			.Bounds
			.Height;

		double viewportHeight = scrollViewer
			.Viewport
			.Height;

		if (point.Y < 0.0 || height > viewportHeight)
		{
			return point.Y;
		}

		return Math.Max(point.Y + height - viewportHeight, 0.0);
	}

	/// <summary>
	/// Scrolls <paramref name="scrollViewer" /> by what <paramref name="findError" /> returns until that is under half a
	/// pixel, at most <see cref="MaxPlacePasses" /> times; <c>false</c> when the error is left, <c>true</c> also when
	/// <paramref name="findError" /> finds nothing to place.
	/// </summary>
	private static bool Settle(ScrollViewer scrollViewer, Func<double?> findError)
	{
		for (int pass = 0; pass < MaxPlacePasses; pass++)
		{
			if (findError() is not { } error || Math.Abs(error) < 0.5)
			{
				return true;
			}

			scrollViewer.Offset += new Vector(0.0, error);

			scrollViewer.UpdateLayout();
		}

		return false;
	}

	/// <summary>
	/// Returns the index of the realized record whose top edge is the closest one at or above the top of
	/// <paramref name="scrollViewer" /> and how far the list is scrolled into it; <c>null</c> if no record qualifies.
	/// </summary>
	private static (int Index, double WithinRecordOffset)? TryGetTopVisibleRecord(ItemsControl list, ScrollViewer scrollViewer)
	{
		int topIndex = -1;

		double bestViewportY = double.NegativeInfinity;

		foreach (Control container in list.GetRealizedContainers())
		{
			if (container.TranslatePoint(default, scrollViewer) is not { } pointInViewport)
			{
				continue;
			}

			double viewportY = pointInViewport.Y;

			if (viewportY <= 0 && viewportY > bestViewportY)
			{
				bestViewportY = viewportY;

				topIndex = list.IndexFromContainer(container);
			}
		}

		// Abs rather than a minus, so a record right at the top is scrolled 0 into, not -0.
		return topIndex < 0 ? null : (topIndex, Math.Abs(bestViewportY));
	}

	/// <summary>
	/// Scrolls <paramref name="scrollViewer" /> towards <paramref name="record" /> once more, and stops following it once the
	/// move is made in full or the record is no longer built.
	/// </summary>
	private void FollowRecord(ScrollViewer scrollViewer, ItemsControl list, DatasetRecordBase record)
	{
		if (FindRevealError(scrollViewer, list, record) is { } error)
		{
			double offset = scrollViewer.Offset.Y + error;

			scrollViewer.Offset = scrollViewer.Offset.WithY(offset);

			// A move cut short by the end of the list waits for the list to grow on. The scroll viewer reports no change for a
			// move made while it reports one, so a move made in full is not checked again.
			if (Math.Abs(scrollViewer.Offset.Y - offset) >= 0.5)
			{
				return;
			}
		}

		_revealSubscription.Disposable = null;
	}

	/// <summary>
	/// Reports the record at the top of the list and how far the list is scrolled into it.
	/// </summary>
	private void ReportTopRecord()
	{
		if (!IsEnabled || AssociatedObject is not { Content: ItemsControl list } scrollViewer)
		{
			return;
		}

		if (TryGetTopVisibleRecord(list, scrollViewer) is not { } anchor)
		{
			return;
		}

		DatasetEditorState state = new()
		{
			TopRecordIndex = anchor.Index,
			WithinRecordOffset = anchor.WithinRecordOffset
		};

		SetCurrentValue(ViewStateProperty, state);
	}

	/// <summary>
	/// Follows <see cref="ScrollViewer.ScrollChanged" /> of <see cref="StyledElementBehavior{T}.AssociatedObject" />,
	/// posted after the layout of the list, so the scroll that the layout itself makes is not reported.
	/// </summary>
	private void SubscribeToScrollChanged()
	{
		if (AssociatedObject is not { } scrollViewer)
		{
			return;
		}

		Dispatcher
			.UIThread
			.Post(() =>
			{
				// A layout-driven event (Extent/Viewport changed but not Offset) is skipped before the pause, so one that
				// ends a scroll does not hide it.
				_scrollSubscription.Disposable = Observable
					.FromEventPattern<EventHandler<ScrollChangedEventArgs>, ScrollChangedEventArgs>(
						x => scrollViewer.ScrollChanged += x,
						x => scrollViewer.ScrollChanged -= x)
					.Where(static x => x.EventArgs.OffsetDelta != default)
					.SetDelay(TimeSpan.FromSeconds(0.5), TimeProvider)
					.Subscribe(_ => ReportTopRecord());
			}, DispatcherPriority.Loaded);
	}

	/// <summary>
	/// Brings back <see cref="ViewState" /> once the behavior is enabled and the list is shown, then follows the scroll.
	/// </summary>
	private void TryStart()
	{
		if (!IsEnabled
			|| _isStarted
			|| AssociatedObject is not { IsLoaded: true, Content: ItemsControl list } scrollViewer)
		{
			return;
		}

		_isStarted = true;

		if (ViewState is { } state)
		{
			BringBack(scrollViewer, list, state);
		}

		SubscribeToScrollChanged();
	}
	#endregion
}
