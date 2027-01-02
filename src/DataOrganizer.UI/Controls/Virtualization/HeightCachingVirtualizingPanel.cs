using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.VisualTree;
using DataOrganizer.UI.Dto;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Reactive.Linq;

namespace DataOrganizer.UI.Controls.Virtualization;

/// <summary>
/// Vertical virtualizing panel that keeps the item at the top in place while heights and items change, and can hold the
/// header of the items there over them.
/// </summary>
internal sealed class HeightCachingVirtualizingPanel : RecyclingPanelBase
{
	#region Properties
	/// <summary>
	/// Type of the items that head those below them: the header of the items at the top stays at the top edge until the next
	/// one pushes it out. <c>null</c> for a list without headers.
	/// </summary>
	public Type? StickyHeaderType
	{
		get => _stickyHeader.ItemType;
		init => _stickyHeader.ItemType = value;
	}
	#endregion

	#region Data
	/// <summary>
	/// Height of the shown part of an item that is enough for the scroll presenter to follow it: the rounding to device pixels
	/// takes less than that away.
	/// </summary>
	private const double MinShownHeight = 1.0;

	/// <summary>
	/// Distance under which two places are the same: at a fractional display scale the sums of heights have an error.
	/// </summary>
	private const double PlaceTolerance = 0.01;

	/// <summary>
	/// Offset under which the scroll presenter takes the list as at its top and keeps no anchor.
	/// </summary>
	private const double TopTolerance = 0.1;

	/// <summary>
	/// Built containers arranged at the places of their items since they took them, so that their bounds show where the items
	/// are.
	/// </summary>
	private readonly HashSet<Control> _arranged = [];

	/// <summary>
	/// Heights and starts of the items.
	/// </summary>
	private readonly ItemHeights _heights = new();

	/// <summary>
	/// Header of the items at the top.
	/// </summary>
	private readonly StickyHeader _stickyHeader;

	/// <summary>
	/// Container that the scroll presenter keeps in place, its only anchor candidate; <c>null</c> while there is none.
	/// </summary>
	private Control? _anchor;

	/// <summary>
	/// Top of the viewport that the items were last measured for, once the scroll presenter has followed its anchor.
	/// </summary>
	private double _anchoredViewportTop;

	/// <summary>
	/// Scroll presenter that keeps the anchor item in place; <c>null</c> while the panel is out of the tree.
	/// </summary>
	private IScrollAnchorProvider? _anchorProvider;

	/// <summary>
	/// Top of the viewport that the items were last arranged for; a measure at another top follows a scroll, not a change
	/// of heights.
	/// </summary>
	private double _arrangedViewportTop;

	/// <summary>
	/// Item that the next layout holds in place instead of the one at the top: the one just brought into view or the one
	/// that takes the place of a removed anchor; <c>null</c> otherwise.
	/// </summary>
	private HeldContainer? _heldItem;

	/// <summary>
	/// <c>True</c> while the panel measures or arranges, when a scroll into view must not start a layout of its own.
	/// </summary>
	private bool _isInLayout;

	/// <summary>
	/// Index of the item that a scroll into view brings into view; -1 otherwise.
	/// </summary>
	private int _scrollToIndex = -1;

	/// <summary>
	/// Scroll viewer that shows the list; <c>null</c> while the panel is out of the tree.
	/// </summary>
	private ScrollViewer? _scrollViewer;

	/// <summary>
	/// Part of the panel that the scroll viewer shows.
	/// </summary>
	private Rect _viewport;
	#endregion

	#region Constructors
	/// <summary>
	/// Follows the part of the panel that the scroll viewer shows, the presses and the items to bring into view.
	/// </summary>
	public HeightCachingVirtualizingPanel()
	{
		_stickyHeader = new StickyHeader(_heights, Realized);

		Observable
			.FromEventPattern<EffectiveViewportChangedEventArgs>(
				x => EffectiveViewportChanged += x,
				x => EffectiveViewportChanged -= x)
			.Subscribe(x => HeightCachingVirtualizingPanel_EffectiveViewportChanged(x.EventArgs));

		this
			.GetObservable(PointerPressedEvent, RoutingStrategies.Tunnel)
			.Subscribe(HeightCachingVirtualizingPanel_PointerPressed);

		this
			.GetObservable(RequestBringIntoViewEvent)
			.Subscribe(HeightCachingVirtualizingPanel_RequestBringIntoView);
	}
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="Layoutable.EffectiveViewportChanged" /> handler.
	/// </summary>
	private void HeightCachingVirtualizingPanel_EffectiveViewportChanged(EffectiveViewportChangedEventArgs e)
	{
		Rect viewport = e.EffectiveViewport.Intersect(new Rect(Bounds.Size));

		if (viewport == _viewport)
		{
			return;
		}

		_viewport = viewport;

		InvalidateMeasure();
	}

	/// <summary>
	/// <see cref="InputElement.PointerPressedEvent" /> handler: a press on the header that sticks to the top edge leads to its
	/// own place in the list, also when it has the focus already and gets no other request to come into view.
	/// </summary>
	private void HeightCachingVirtualizingPanel_PointerPressed(PointerPressedEventArgs e)
	{
		if (e.Properties.IsLeftButtonPressed
			&& FindContainer(e.Source as Visual) is { } container
			&& _stickyHeader.IsStuck(container))
		{
			container.BringIntoView();
		}
	}

	/// <summary>
	/// <see cref="Control.RequestBringIntoViewEvent" /> handler: an item comes into view below the header that sticks to the
	/// top edge, and that header at its own place in the list.
	/// </summary>
	private void HeightCachingVirtualizingPanel_RequestBringIntoView(RequestBringIntoViewEventArgs e)
	{
		if (StickyHeaderType is null || FindContainer(e.TargetObject) is not { } container)
		{
			return;
		}

		IReadOnlyList<object?> items = Items;

		int index = Realized.GetIndex(container);

		double start = _heights.GetStart(items, index);

		if (_stickyHeader.IsStuck(container))
		{
			e.TargetRect = e.TargetRect.Translate(new Vector(0.0, start - container.Bounds.Top));

			// A layout that waits already is not the one at that place.
			if (IsMeasureValid)
			{
				_heldItem = new HeldContainer(container, start);
			}
		}
		else if (_stickyHeader.FindIndex(items, index) is >= 0 and int header && header != index)
		{
			e.TargetRect = e.TargetRect.Inflate(new Thickness(0.0, _heights.GetHeight(items, header), 0.0, 0.0));
		}
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override Size ArrangeOverride(Size finalSize)
	{
		_isInLayout = true;

		try
		{
			IReadOnlyList<object?> items = Items;

			_arrangedViewportTop = _viewport.Top;

			int header = FindHeader(items, _anchoredViewportTop);

			Control? stickyContainer = null;

			foreach (Control container in Realized.Containers)
			{
				int index = Realized.GetIndex(container);

				double start = _heights.GetStart(items, index);

				double top = index == header
					? _stickyHeader.GetTop(items, index, _anchoredViewportTop)
					: start;

				ArrangeAt(container, top, finalSize.Width);

				if (top > start + PlaceTolerance)
				{
					stickyContainer = container;

					_ = _arranged.Remove(container);
				}
				else
				{
					_ = _arranged.Add(container);
				}
			}

			_stickyHeader.Stick(stickyContainer, stickyContainer is null ? null : FindTopContainer());

			return finalSize;
		}
		finally
		{
			_isInLayout = false;
		}
	}

	/// <inheritdoc />
	protected override IInputElement? GetControl(
		NavigationDirection direction,
		IInputElement? from,
		bool wrap)
	{
		int count = Items.Count;

		int fromIndex = from is Control control ? IndexFromContainer(control) : -1;

		if (count == 0 || (fromIndex < 0 && direction is not NavigationDirection.First and not NavigationDirection.Last))
		{
			return null;
		}

		int? toIndex = direction switch
		{
			NavigationDirection.First => 0,
			NavigationDirection.Last => count - 1,
			NavigationDirection.Next or NavigationDirection.Down => fromIndex + 1,
			NavigationDirection.Previous or NavigationDirection.Up => fromIndex - 1,
			NavigationDirection.Left or NavigationDirection.Right => fromIndex,
			_ => null
		};

		if (toIndex is not { } index)
		{
			return null;
		}

		if (index == fromIndex)
		{
			return from;
		}

		if (wrap)
		{
			index = (index + count) % count;
		}

		return index < 0 || index >= count ? null : ScrollIntoView(index);
	}

	/// <inheritdoc />
	protected override Size MeasureOverride(Size availableSize)
	{
		IReadOnlyList<object?> items = Items;

		if (items.Count == 0)
		{
			foreach (Control container in Realized.Containers.ToArray())
			{
				Recycle(container);
			}

			return default;
		}

		// The layout rounds the place of each item on its own: items that start off the pixel grid part or overlap by a pixel,
		// and the list ends a pixel past its last item.
		_heights.LayoutScale = LayoutHelper.GetLayoutScale(this);

		_isInLayout = true;

		try
		{
			return MeasureItems(items, availableSize);
		}
		finally
		{
			_isInLayout = false;
		}
	}

	/// <inheritdoc />
	protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
	{
		base.OnAttachedToVisualTree(e);

		_anchorProvider = this.FindAncestorOfType<IScrollAnchorProvider>();

		_scrollViewer = this.FindAncestorOfType<ScrollViewer>();
	}

	/// <inheritdoc />
	protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
	{
		base.OnDetachedFromVisualTree(e);

		_anchor = null;

		_anchorProvider = null;

		_scrollViewer = null;
	}

	/// <inheritdoc />
	protected override void OnItemsChanged(IReadOnlyList<object?> items, NotifyCollectionChangedEventArgs e)
	{
		// Read before the items are renumbered.
		HeldContainer? freed = _stickyHeader.FindUncovered(e) ?? FindRemovedAnchor(e);

		_heights.ApplyChange(e);

		InvalidateMeasure();

		// A reset is renumbered too: the containers of the items gone go to the pool, the others stay with their items.
		foreach (Control container in Realized.Renumber(items, e, ItemContainerGenerator!.ItemContainerIndexChanged))
		{
			Recycle(container);
		}

		// The view of a removed item leaves the tree: hidden there, it would keep its popups on the screen and its text.
		if (e.Action == NotifyCollectionChangedAction.Remove)
		{
			RemoveSpares();
		}

		if (freed is not { } place)
		{
			return;
		}

		// The header stays at the top without its items. The item that comes to the index of a removed one takes its place on
		// the screen: the items below move up, instead of the items above moving down.
		Control? successor = Realized.GetIndex(place.Container) >= 0
			? place.Container
			: Realized.GetContainer(e.OldStartingIndex);

		if (successor is not null)
		{
			_heldItem = place with { Container = successor };
		}
	}

	/// <inheritdoc />
	protected override void OnKeyDown(KeyEventArgs e)
	{
		base.OnKeyDown(e);

		IReadOnlyList<object?> items = Items;

		if (e.Key is not (Key.PageUp or Key.PageDown)
			|| FindHeader(items, _viewport.Top) is not (>= 0 and int header)
			|| _scrollViewer is not { } scrollViewer)
		{
			return;
		}

		// The scroll viewer would scroll by the whole height and leave the last item of the page under the header.
		double page = scrollViewer.Viewport.Height - _heights.GetHeight(items, header);

		scrollViewer.Offset += new Vector(0.0, e.Key == Key.PageUp ? -page : page);

		e.Handled = true;
	}

	/// <inheritdoc />
	protected override void Recycle(Control container)
	{
		if (ReferenceEquals(container, _anchor))
		{
			SetAnchor(null);
		}

		_ = _arranged.Remove(container);

		_stickyHeader.Release(container);

		base.Recycle(container);
	}

	/// <inheritdoc />
	protected override Control? ScrollIntoView(int index)
	{
		if (_isInLayout
			|| index < 0
			|| index >= Items.Count
			|| !IsEffectivelyVisible)
		{
			return null;
		}

		if (Realized.GetContainer(index) is { } realized)
		{
			realized.BringIntoView();

			return realized;
		}

		double expectedStart = _heights.GetStart(Items, index);

		_scrollToIndex = index;

		try
		{
			// The layout builds the item where its start is, then the scroll viewer brings it into view.
			InvalidateMeasure();

			UpdateLayout();
		}
		finally
		{
			_scrollToIndex = -1;
		}

		if (Realized.GetContainer(index) is not { } container)
		{
			return null;
		}

		double start = _heights.GetStart(Items, index);

		// The heights just measured may have moved the item to the other side of the viewport, or into it.
		_scrollViewer?.Offset += new Vector(0.0, start - expectedStart);

		container.BringIntoView();

		// The layout at the new place holds the item there, while those above it get measured.
		_heldItem = new HeldContainer(container, start);

		UpdateLayout();

		_heldItem = null;

		return Realized.GetContainer(index);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Arranges a container at a place of the list.
	/// </summary>
	private static void ArrangeAt(
		Control container,
		double top,
		double width)
	{
		container.Arrange(new Rect(
			0.0,
			top,
			width,
			container.DesiredSize.Height));
	}

	/// <summary>
	/// Returns the item at the top of the viewport by the heights and the estimate, and where it starts against the
	/// viewport; at the end of the list, the last item, which is then placed at the bottom of the viewport.
	/// </summary>
	private LayoutAnchor EstimateAnchor(
		IReadOnlyList<object?> items,
		double viewportTop,
		double viewportHeight)
	{
		if (IsAtEnd(
			items,
			viewportTop,
			viewportHeight))
		{
			int last = items.Count - 1;

			return new()
			{
				Index = last,
				IsEnd = true,
				IsSeeded = true,
				Y = _heights.GetStart(items, last) - viewportTop
			};
		}

		int index = _heights.IndexAt(items, viewportTop);

		return new()
		{
			Index = index,

			// A jump has no anchor of the presenter: the panel seeds one where the estimate put it, so that the presenter
			// follows it when the measured heights move it.
			IsSeeded = viewportTop >= TopTolerance,
			Y = _heights.GetStart(items, index) - viewportTop
		};
	}

	/// <summary>
	/// Returns the item that the others are laid out from: the one to bring into view, the one to hold at a place of its own,
	/// the one shown at the top or, after a jump, the one the estimate gives.
	/// </summary>
	private LayoutAnchor FindAnchor(
		IReadOnlyList<object?> items,
		double viewportTop,
		double viewportHeight)
	{
		if (_scrollToIndex >= 0 && _scrollToIndex < items.Count)
		{
			return new()
			{
				Index = _scrollToIndex,
				Y = Math.Clamp(_heights.GetStart(items, _scrollToIndex) - viewportTop, 0.0, Math.Max(0.0, viewportHeight))
			};
		}

		if (viewportTop >= TopTolerance
			&& _heldItem is { } held
			&& Realized.GetIndex(held.Container) is >= 0 and int heldIndex)
		{
			return new()
			{
				Index = heldIndex,

				// Seeded at that place, so that the presenter holds the item there.
				IsSeeded = true,
				Y = held.Top - viewportTop
			};
		}

		if (FindTopItemToHold(items, viewportTop, viewportHeight) is { } top)
		{
			// The item at the top, not the one nearest to it that the presenter would pick: a group that collapses while
			// the list is scrolled into it stays the item held.
			return new()
			{
				Index = Realized.GetIndex(top),
				IsHeld = true,
				Y = top.Bounds.Top - viewportTop
			};
		}

		return EstimateAnchor(
			items,
			viewportTop,
			viewportHeight);
	}

	/// <summary>
	/// Returns the container that holds <paramref name="visual" />; <c>null</c> when it is not in a realized item.
	/// </summary>
	private Control? FindContainer(Visual? visual)
	{
		for (; visual is not null && visual != this; visual = visual.GetVisualParent())
		{
			if (visual is Control control && Realized.GetIndex(control) >= 0)
			{
				return control;
			}
		}

		return null;
	}

	/// <summary>
	/// Returns the index of the header of the item at <paramref name="viewportTop" />; -1 when there is none.
	/// </summary>
	private int FindHeader(IReadOnlyList<object?> items, double viewportTop)
	{
		return _stickyHeader.FindIndex(items, _heights.IndexAt(items, viewportTop + PlaceTolerance));
	}

	/// <summary>
	/// Returns the indexes of the items kept built out of view too: the header of the items at
	/// <paramref name="viewportTop" /> and the item with the focus.
	/// </summary>
	private IEnumerable<int> FindItemsKeptBuilt(IReadOnlyList<object?> items, double viewportTop)
	{
		if (FindHeader(items, viewportTop) is >= 0 and int header)
		{
			yield return header;
		}

		if (FindContainer(TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as Visual) is { } focused)
		{
			yield return Realized.GetIndex(focused);
		}
	}

	/// <summary>
	/// Returns the anchor of the scroll presenter and its place when <paramref name="e" />, not applied yet, removes its item;
	/// <c>null</c> otherwise.
	/// </summary>
	private HeldContainer? FindRemovedAnchor(NotifyCollectionChangedEventArgs e)
	{
		return _anchor is { } anchor && Realized.IsRemoved(anchor, e)
			? new HeldContainer(anchor, anchor.Bounds.Top)
			: null;
	}

	/// <summary>
	/// Returns the topmost built item that the viewport shows, by its last arrange; <c>null</c> when it shows none.
	/// </summary>
	private Control? FindTopContainer()
	{
		// A container built since the last arrange still has the bounds of the item it held before.
		return _arranged
			.Where(x => x.Bounds.Bottom > _viewport.Top + PlaceTolerance && x.Bounds.Top < _viewport.Bottom - PlaceTolerance)
			.MinBy(static x => x.Bounds.Top);
	}

	/// <summary>
	/// Returns the topmost built item that the viewport shows, to hold in place; <c>null</c> at the top of the list and after
	/// a scroll that reaches its end.
	/// </summary>
	private Control? FindTopItemToHold(
		IReadOnlyList<object?> items,
		double viewportTop,
		double viewportHeight)
	{
		// A scroll that reaches the end holds the end: an item built before it and still shown, held at the top, would let
		// the items measured below it push the end out of view.
		if (viewportTop < TopTolerance || (!viewportTop.Equals(_arrangedViewportTop) && IsAtEnd(items, viewportTop, viewportHeight)))
		{
			return null;
		}

		return FindTopContainer();
	}

	/// <summary>
	/// Makes the visual ancestors up to the scroll presenter arrange again, so the presenter keeps its anchor in place.
	/// </summary>
	private void InvalidateArrangeUpToPresenter()
	{
		for (Visual? visual = this.GetVisualParent(); visual is Layoutable layoutable; visual = visual.GetVisualParent())
		{
			layoutable.InvalidateArrange();

			if (ReferenceEquals(visual, _anchorProvider))
			{
				return;
			}
		}
	}

	/// <summary>
	/// Whether the viewport, scrolled off the top, reaches the end of the list by the heights and the estimate.
	/// </summary>
	private bool IsAtEnd(
		IReadOnlyList<object?> items,
		double viewportTop,
		double viewportHeight)
	{
		return viewportTop >= TopTolerance && viewportTop + viewportHeight >= _heights.GetExtent(items) - 0.5;
	}

	/// <summary>
	/// Builds the items from the anchor down to the bottom of the viewport and up to its top, those kept built out of view
	/// too, and sends the rest to the pool.
	/// </summary>
	private Size MeasureItems(IReadOnlyList<object?> items, Size availableSize)
	{
		Size childSize = new(availableSize.Width, double.PositiveInfinity);

		HashSet<Control> kept = [];

		double width = 0.0;

		double viewportTop = _viewport.Top;

		double viewportHeight = _viewport.Height;

		LayoutAnchor anchor = FindAnchor(
			items,
			viewportTop,
			viewportHeight);

		_heldItem = null;

		int anchorIndex = anchor.Index;

		double anchorY = anchor.Y;

		bool isSeededAnchor = anchor.IsSeeded;

		double Realize(int index)
		{
			Control container = Realized.GetContainer(index) ?? CreateContainer(items[index], index);

			kept.Add(container);

			container.Measure(childSize);

			width = Math.Max(width, container.DesiredSize.Width);

			if (items[index] is { } item)
			{
				_heights.SetHeight(item, container.DesiredSize.Height);
			}

			return container.DesiredSize.Height;
		}

		// Where an item ends against the top of the viewport; its margins are no part of it on the screen.
		double GetBottom(int index, double itemY)
		{
			double height = Realize(index);

			Thickness margin = Realized.GetContainer(index)!.Margin;

			return itemY + height - margin.Top - margin.Bottom;
		}

		// The item at the top that shrinks out of view, as a group collapsed while the list is scrolled into it, shows from
		// its start at the top instead.
		if (anchor.IsHeld && GetBottom(anchorIndex, anchorY) <= PlaceTolerance)
		{
			anchorY = 0.0;

			isSeededAnchor = true;
		}

		// The presenter follows only an item in view and at its own place: one that ends above the viewport, as an item shorter
		// than its estimate, or a header about to stick to the top edge leaves the role to the next one.
		while ((isSeededAnchor && anchorIndex < items.Count - 1 && GetBottom(anchorIndex, anchorY) < MinShownHeight)
			|| (anchorY < 0.0 && _stickyHeader.HeadsItems(items, anchorIndex)))
		{
			anchorY += Realize(anchorIndex);

			anchorIndex++;

			isSeededAnchor = true;
		}

		double y = anchorY;

		for (int index = anchorIndex; index < items.Count; index++)
		{
			y += Realize(index);

			if (y >= viewportHeight)
			{
				break;
			}
		}

		if (anchor.IsEnd)
		{
			anchorY = viewportHeight - Realized.GetContainer(anchorIndex)!.DesiredSize.Height;
		}

		double oldAnchorTop = viewportTop + anchorY;

		y = anchorY;

		for (int index = anchorIndex - 1; index >= 0 && y > 0.0; index--)
		{
			y -= Realize(index);
		}

		foreach (int index in FindItemsKeptBuilt(items, _heights.GetStart(items, anchorIndex) - anchorY))
		{
			_ = Realize(index);
		}

		if (isSeededAnchor && Realized.GetContainer(anchorIndex) is { } seeded)
		{
			ArrangeAt(seeded, oldAnchorTop, availableSize.Width);
		}

		foreach (Control container in Realized.Containers.Where(x => !kept.Contains(x)).ToArray())
		{
			Recycle(container);
		}

		bool isPresenterAnchor = anchor.IsHeld || isSeededAnchor;

		SetAnchor(isPresenterAnchor ? Realized.GetContainer(anchorIndex) : null);

		double anchorMove = isPresenterAnchor ? _heights.GetStart(items, anchorIndex) - oldAnchorTop : 0.0;

		_anchoredViewportTop = viewportTop + anchorMove;

		// The presenter keeps its anchor in place only while it arranges the panel itself, which a layout that keeps the
		// size of the panel does not make it do.
		if (Math.Abs(anchorMove) > PlaceTolerance)
		{
			InvalidateArrangeUpToPresenter();
		}

		return new Size(
			double.IsInfinity(availableSize.Width) ? width : Math.Min(width, availableSize.Width),
			_heights.GetExtent(items));
	}

	/// <summary>
	/// Makes <paramref name="container" /> the only item that the scroll presenter keeps in place; <c>null</c> for none.
	/// </summary>
	private void SetAnchor(Control? container)
	{
		// The presenter keeps in place the candidate nearest to the top, so the item to hold is its only one.
		if (_anchor is not null && !ReferenceEquals(_anchor, container))
		{
			_anchorProvider?.UnregisterAnchorCandidate(_anchor);
		}

		_anchor = container;

		if (container is null)
		{
			return;
		}

		_anchorProvider?.RegisterAnchorCandidate(container);
	}
	#endregion
}
