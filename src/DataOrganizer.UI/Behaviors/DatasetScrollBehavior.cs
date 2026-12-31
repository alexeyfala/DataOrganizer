using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avalonia.Xaml.Interactivity;
using CommunityToolkit.Mvvm.Input;
using DataOrganizer.Documents.DatasetRecords.Dto;
using DataOrganizer.Documents.DatasetRecords.Helpers;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.UI.Dto;
using DataOrganizer.UI.Extensions.Views;
using DataOrganizer.UI.Views;
using System;
using System.Linq;
using System.Reactive.Disposables;
using System.Reactive.Linq;

namespace DataOrganizer.UI.Behaviors;

/// <summary>
/// Keeps the place of the records in the associated <see cref="ScrollViewer" />: once enabled, brings back
/// <see cref="ViewState" /> and then reports the record at the top after each scroll; also scrolls to either edge by its
/// commands, and to each record of <see cref="ScrollToRecordSignal" /> and <see cref="ShowRecordSignal" />, whose note it
/// opens when asked to.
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
	/// Records to show in the middle of the list with the groups around them open; a list out of sight or not enabled yet
	/// shows the last one once it can, in place of <see cref="ViewState" />.
	/// </summary>
	public IObservable<ShownRecord>? ShowRecordSignal
	{
		get => GetValue(ShowRecordSignalProperty);
		set => SetValue(ShowRecordSignalProperty, value);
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
	/// Identifies the <see cref="ShowRecordSignal" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<IObservable<ShownRecord>?> ShowRecordSignalProperty = AvaloniaProperty
		.Register<DatasetScrollBehavior, IObservable<ShownRecord>?>(name: nameof(ShowRecordSignal));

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

	/// <summary>
	/// Record of the last <see cref="ShowRecordSignal" />, not shown yet.
	/// </summary>
	private ShownRecord? _pendingRecord;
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
	/// Creates the scroll commands and follows <see cref="StyledElementBehavior.IsEnabledProperty" />,
	/// <see cref="ScrollToRecordSignal" /> and <see cref="ShowRecordSignal" />.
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

		this
			.GetObservable(ShowRecordSignalProperty)
			.Select(static x => x ?? Observable.Never<ShownRecord>())
			.Switch()
			.Subscribe(ShowRecordSignal_OnNext);
	}
	#endregion

	#region Event Handlers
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

		if (!IsEnabled || AssociatedObject is not { Content: ItemsControl list } scrollViewer)
		{
			return;
		}

		// The list lays out the record added just now.
		BuildRecord(scrollViewer, list, record);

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

	/// <summary>
	/// <see cref="ShowRecordSignal" /> <see cref="IObserver{T}.OnNext" /> handler.
	/// </summary>
	private void ShowRecordSignal_OnNext(ShownRecord record)
	{
		_pendingRecord = record;

		ShowPendingRecord();
	}
	#endregion

	#region Methods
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

		base.OnDetaching();
	}

	/// <inheritdoc />
	protected override void OnLoaded()
	{
		base.OnLoaded();

		TryStart();

		ShowPendingRecord();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Brings the record of <paramref name="state" /> to the top of <paramref name="scrollViewer" />, scrolled as far into
	/// it as it was, or from its start if the offset lies outside it; a list that cannot build the record, such as a hidden
	/// one, stays where it is.
	/// </summary>
	private static void BringBack(
		ScrollViewer scrollViewer,
		ItemsControl list,
		DatasetEditorState state)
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

			// A record that has become shorter than the offset into it, as a group collapsed since, would be out of view, and
			// a negative offset, as a file edited by hand may hold, would leave the record out of place.
			double withinRecordOffset = state.WithinRecordOffset >= 0.0 && state.WithinRecordOffset < container.Bounds.Height
				? state.WithinRecordOffset
				: 0.0;

			// Near the end a move can fall short, as the list corrects its estimated end; a record too near the end never
			// comes up to its place, and the passes run out.
			return top.Y + withinRecordOffset;
		}

		_ = Settle(scrollViewer, FindError);
	}

	/// <summary>
	/// Lays out the list and scrolls it to <paramref name="record" />, or to the group at the root that holds it, when the list
	/// has not built that one yet.
	/// </summary>
	private static void BuildRecord(
		ScrollViewer scrollViewer,
		ItemsControl list,
		DatasetRecordBase record)
	{
		scrollViewer.UpdateLayout();

		if (DatasetRecordTree.FindTopRecord(list.Items.OfType<DatasetRecordBase>(), record) is not { } top
			|| list.ContainerFromItem(top) is not null)
		{
			return;
		}

		list.ScrollIntoView(top);
	}

	/// <summary>
	/// Returns how far <paramref name="scrollViewer" /> has to scroll to bring the row of <paramref name="record" />, the header
	/// of a group, to its middle, or to its top when the row is higher; <c>null</c> while the list has not built the record.
	/// </summary>
	private static double? FindMiddleError(
		ScrollViewer scrollViewer,
		ItemsControl list,
		DatasetRecordBase record)
	{
		if (FindRow(list, record) is not { } row || row.TranslatePoint(default, scrollViewer) is not { } point)
		{
			return null;
		}

		// At either edge of the list a move falls short, and the passes run out.
		double top = Math.Max((scrollViewer.Viewport.Height - row.Bounds.Height) / 2.0, 0.0);

		return point.Y - top;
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
	private static double? FindRevealError(
		ScrollViewer scrollViewer,
		ItemsControl list,
		DatasetRecordBase record)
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
	/// Finds the row of <paramref name="record" />, the header of a group; <c>null</c> while <paramref name="list" /> has not
	/// built the record.
	/// </summary>
	private static Control? FindRow(ItemsControl list, DatasetRecordBase record)
	{
		return FindRecordView(list, record)?
			.GetVisualDescendants()
			.OfType<Control>()
			.FirstOrDefault(x => DatasetSelectionBehavior.GetIsRow(x) && x.DataContext == record);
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
	/// Opens the note of a shown record at a piece of it.
	/// </summary>
	private static void ShowNote(
		ItemsControl list,
		DatasetRecordBase record,
		TextPlace place)
	{
		FindRow(list, record)?
			.GetVisualDescendants()
			.OfType<NoteView>()
			.FirstOrDefault()?
			.ShowPlace(place);
	}

	/// <summary>
	/// Returns the index of the realized record whose top edge is the closest one at or above the top of
	/// <paramref name="scrollViewer" /> and how far the list is scrolled into it; <c>null</c> if no record qualifies.
	/// </summary>
	private static DatasetEditorState? TryGetTopVisibleRecord(ItemsControl list, ScrollViewer scrollViewer)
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

		if (topIndex < 0)
		{
			return null;
		}

		return new DatasetEditorState
		{
			TopRecordIndex = topIndex,
			// Abs rather than a minus, so a record right at the top is scrolled 0 into, not -0.
			WithinRecordOffset = Math.Abs(bestViewportY)
		};
	}

	/// <summary>
	/// Scrolls <paramref name="scrollViewer" /> towards <paramref name="record" /> once more, and stops following it once the
	/// move is made in full or the record is no longer built.
	/// </summary>
	private void FollowRecord(
		ScrollViewer scrollViewer,
		ItemsControl list,
		DatasetRecordBase record)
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

		if (TryGetTopVisibleRecord(list, scrollViewer) is not { } state)
		{
			return;
		}

		SetCurrentValue(ViewStateProperty, state);
	}

	/// <summary>
	/// Shows the record of the last <see cref="ShowRecordSignal" /> once the list is started and shown, and reports the place.
	/// </summary>
	private void ShowPendingRecord()
	{
		if (!_isStarted
			|| _pendingRecord is not { Record: { } record } shown
			|| AssociatedObject is not { Content: ItemsControl list } scrollViewer)
		{
			return;
		}

		_pendingRecord = null;

		BuildRecord(scrollViewer, list, record);

		if (FindRecordView(list, record) is not { } view)
		{
			return;
		}

		// A group opened for the record would grow by an animation, and until its end the list could not scroll far enough.
		foreach (Expander group in view.GetVisualAncestors().TakeWhile(x => x != scrollViewer).OfType<Expander>())
		{
			group.SkipTransitions();
		}

		_ = Settle(scrollViewer, () => FindMiddleError(scrollViewer, list, record));

		// The subscription may start only after this scroll, and a list in its place already does not scroll at all.
		ReportTopRecord();

		if (shown.NotePlace is not { } notePlace)
		{
			return;
		}

		// A record built just now shows its note only once it has loaded, and the list takes the focus by then, which would end
		// the selection in the note.
		Dispatcher
			.UIThread
			.Post(() => ShowNote(list, record, notePlace), DispatcherPriority.Background);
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
	/// Brings back <see cref="ViewState" /> once the behavior is enabled and the list is shown, shows the record that waits for
	/// the list, if any, then follows the scroll.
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

		ShowPendingRecord();

		SubscribeToScrollChanged();
	}
	#endregion
}
