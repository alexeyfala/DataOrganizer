using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;
using CommunityToolkit.Mvvm.Input;
using DataOrganizer.Documents.DatasetRecords.Dto;
using DataOrganizer.UI.Extensions.Views;
using System;
using System.Reactive.Disposables;
using System.Reactive.Linq;

namespace DataOrganizer.UI.Behaviors;

/// <summary>
/// Keeps the place of the records in the associated <see cref="ScrollViewer" />: once enabled, brings back
/// <see cref="ViewState" /> and then reports the record at the top after each scroll; also scrolls to either edge, by its
/// commands and by Home and End.
/// </summary>
internal sealed class DatasetScrollBehavior : StyledElementBehavior<ScrollViewer>
{
	#region Properties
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
	/// Creates the scroll commands and follows <see cref="StyledElementBehavior.IsEnabledProperty" />.
	/// </summary>
	public DatasetScrollBehavior()
	{
		ScrollToEndCommand = new(() => AssociatedObject?.ScrollToEnd());

		ScrollToTopCommand = new(() => AssociatedObject?.ScrollToHome());

		this
			.GetObservable(IsEnabledProperty)
			.Subscribe(IsEnabledProperty_Changed);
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
			return;
		}

		TryStart();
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
		_scrollSubscription.Disposable = null;

		base.OnDetachedFromVisualTree();
	}

	/// <inheritdoc />
	protected override void OnDetaching()
	{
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

		for (int pass = 0; pass < MaxPlacePasses; pass++)
		{
			if (list.ContainerFromIndex(index) is null)
			{
				list.ScrollIntoView(index);
			}

			if (list.ContainerFromIndex(index) is not { } container || container.TranslatePoint(default, scrollViewer) is not { } top)
			{
				return;
			}

			// A record that has become shorter than the offset into it, as a group collapsed since, would be out of view.
			double withinRecordOffset = state.WithinRecordOffset < container.Bounds.Height
				? state.WithinRecordOffset
				: 0.0;

			// Near the end a move can fall short, as the list corrects its estimated end; a record too near the end never
			// comes up to its place, and the passes run out.
			double error = top.Y + withinRecordOffset;

			if (Math.Abs(error) < 0.5)
			{
				return;
			}

			scrollViewer.Offset += new Vector(0.0, error);

			scrollViewer.UpdateLayout();
		}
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
