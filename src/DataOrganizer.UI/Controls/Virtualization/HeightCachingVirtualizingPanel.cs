using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Generators;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.VisualTree;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;

namespace DataOrganizer.UI.Controls.Virtualization;

/// <summary>
/// Vertical virtualizing panel that keeps the item at the top in place while heights and items change. Each item needs a
/// container and must be an object of its own.
/// </summary>
internal sealed class HeightCachingVirtualizingPanel : VirtualizingPanel
{
	#region Data
	/// <summary>
	/// Offset under which the scroll presenter takes the list as at its top and keeps no anchor.
	/// </summary>
	private const double TopTolerance = 0.1;

	/// <summary>
	/// Built containers arranged since they took their items, so that their bounds show where the items are.
	/// </summary>
	private readonly HashSet<Control> _arranged = [];

	/// <summary>
	/// Heights and starts of the items.
	/// </summary>
	private readonly ItemHeights _heights = new();

	/// <summary>
	/// Spare containers, hidden in the tree.
	/// </summary>
	private readonly ContainerPool _pool = new();

	/// <summary>
	/// Containers built for items.
	/// </summary>
	private readonly RealizedItems _realized = new();

	/// <summary>
	/// Container that the scroll presenter keeps in place, its only anchor candidate; <c>null</c> while there is none.
	/// </summary>
	private Control? _anchor;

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
	/// <c>True</c> while the panel measures or arranges, when a scroll into view must not start a layout of its own.
	/// </summary>
	private bool _isInLayout;

	/// <summary>
	/// Index of the item that a scroll into view brings into view; -1 otherwise.
	/// </summary>
	private int _scrollToIndex = -1;

	/// <summary>
	/// Item that came to the index of a removed anchor, with the top of the anchor it takes on the screen; <c>null</c> otherwise.
	/// </summary>
	private (Control Container, double Top)? _successor;

	/// <summary>
	/// Part of the panel that the scroll viewer shows.
	/// </summary>
	private Rect _viewport;
	#endregion

	#region Constructors
	/// <summary>
	/// Follows the part of the panel that the scroll viewer shows.
	/// </summary>
	public HeightCachingVirtualizingPanel()
	{
		EffectiveViewportChanged += HeightCachingVirtualizingPanel_EffectiveViewportChanged;
	}
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="Layoutable.EffectiveViewportChanged" /> handler.
	/// </summary>
	private void HeightCachingVirtualizingPanel_EffectiveViewportChanged(object? sender, EffectiveViewportChangedEventArgs e)
	{
		Rect viewport = e.EffectiveViewport.Intersect(new Rect(Bounds.Size));

		if (viewport == _viewport)
		{
			return;
		}

		_viewport = viewport;

		InvalidateMeasure();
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

			foreach (Control container in _realized.Containers)
			{
				Rect rect = new(
					0.0,
					_heights.GetStart(items, _realized.GetIndex(container)),
					finalSize.Width,
					container.DesiredSize.Height);

				container.Arrange(rect);

				_ = _arranged.Add(container);
			}

			return finalSize;
		}
		finally
		{
			_isInLayout = false;
		}
	}

	/// <inheritdoc />
	protected override Control? ContainerFromIndex(int index) => _realized.GetContainer(index);

	/// <inheritdoc />
	protected override IInputElement? GetControl(NavigationDirection direction, IInputElement? from, bool wrap)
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
	protected override IEnumerable<Control>? GetRealizedContainers() => _realized.Containers;

	/// <inheritdoc />
	protected override int IndexFromContainer(Control container) => _realized.GetIndex(container);

	/// <inheritdoc />
	protected override Size MeasureOverride(Size availableSize)
	{
		IReadOnlyList<object?> items = Items;

		if (items.Count == 0)
		{
			foreach (Control container in _realized.Containers.ToArray())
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
	}

	/// <inheritdoc />
	protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
	{
		base.OnDetachedFromVisualTree(e);

		_anchor = null;

		_anchorProvider = null;
	}

	/// <inheritdoc />
	protected override void OnItemsChanged(IReadOnlyList<object?> items, NotifyCollectionChangedEventArgs e)
	{
		// Read before the items are renumbered.
		double? removedAnchorTop = FindRemovedAnchor(e)?.Bounds.Top;

		_heights.ApplyChange(e);

		InvalidateMeasure();

		// A reset is renumbered too: the containers of the items gone go to the pool, the others stay with their items.
		foreach (Control container in _realized.Renumber(items, ItemContainerGenerator!.ItemContainerIndexChanged))
		{
			Recycle(container);
		}

		// The item that comes to the index of a removed anchor takes its place on the screen: the items below move up, instead
		// of the items above moving down.
		if (removedAnchorTop is { } top && _realized.GetContainer(e.OldStartingIndex) is { } successor)
		{
			_successor = (successor, top);
		}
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

		if (_realized.GetContainer(index) is { } realized)
		{
			realized.BringIntoView();

			return realized;
		}

		_scrollToIndex = index;

		try
		{
			// The layout builds the item where its start is, then the scroll viewer brings it into view.
			InvalidateMeasure();

			UpdateLayout();

			if (_realized.GetContainer(index) is not { } container)
			{
				return null;
			}

			container.BringIntoView();

			UpdateLayout();

			return _realized.GetContainer(index);
		}
		finally
		{
			_scrollToIndex = -1;
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Builds a container for an item: a spare one of its recycle key, else a new one.
	/// </summary>
	private Control CreateContainer(object? item, int index)
	{
		ItemContainerGenerator generator = ItemContainerGenerator!;

		if (!generator.NeedsContainer(item, index, out object? recycleKey))
		{
			throw new InvalidOperationException(
				$"{nameof(HeightCachingVirtualizingPanel)} needs a container for every item, but item {index} is its own container.");
		}

		Control container;

		if (recycleKey is not null && _pool.TryTake(recycleKey, out Control? spare))
		{
			container = spare;

			container.SetCurrentValue(IsVisibleProperty, true);

			generator.PrepareItemContainer(
				container,
				item,
				index);
		}
		else
		{
			container = generator.CreateContainer(item, index, recycleKey);

			if (recycleKey is not null)
			{
				_pool.Register(container, recycleKey);
			}

			generator.PrepareItemContainer(
				container,
				item,
				index);

			AddInternalChild(container);
		}

		_realized.Add(
			container,
			index,
			item);

		generator.ItemContainerPrepared(
			container,
			item,
			index);

		return container;
	}

	/// <summary>
	/// Returns the item at the top of the viewport by the heights and the estimate, and where it starts against the
	/// viewport; at the end of the list, the last item, which is then placed at the bottom of the viewport.
	/// </summary>
	private (int Index, double Y, bool IsEnd) EstimateAnchor(IReadOnlyList<object?> items, double viewportTop, double viewportHeight)
	{
		if (IsAtEnd(items, viewportTop, viewportHeight))
		{
			int last = items.Count - 1;

			return (last, _heights.GetStart(items, last) - viewportTop, true);
		}

		int index = _heights.IndexAt(items, viewportTop);

		return (index, _heights.GetStart(items, index) - viewportTop, false);
	}

	/// <summary>
	/// Returns the container that holds the focused element; <c>null</c> when the focus is not in a realized item.
	/// </summary>
	private Control? FindFocusedContainer()
	{
		for (Visual? visual = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as Visual;
			visual is not null && visual != this;
			visual = visual.GetVisualParent())
		{
			if (visual is Control control && _realized.GetIndex(control) >= 0)
			{
				return control;
			}
		}

		return null;
	}

	/// <summary>
	/// Returns the anchor of the scroll presenter when <paramref name="e" /> removes its item; <c>null</c> otherwise.
	/// </summary>
	private Control? FindRemovedAnchor(NotifyCollectionChangedEventArgs e)
	{
		if (e.Action != NotifyCollectionChangedAction.Remove || _anchor is not { } anchor)
		{
			return null;
		}

		int index = _realized.GetIndex(anchor);

		return index >= e.OldStartingIndex && index < e.OldStartingIndex + e.OldItems!.Count ? anchor : null;
	}

	/// <summary>
	/// Returns the topmost built item that the viewport shows, by its last arrange; <c>null</c> when it shows none.
	/// </summary>
	private Control? FindTopContainer()
	{
		// A container built since the last arrange still has the bounds of the item it held before.
		return _arranged
			.Where(x => x.Bounds.Bottom > _viewport.Top && x.Bounds.Top < _viewport.Bottom)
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
	/// Builds the items from the anchor down to the bottom of the viewport and up to its top, the focused one too, and
	/// sends the rest to the pool.
	/// </summary>
	private Size MeasureItems(IReadOnlyList<object?> items, Size availableSize)
	{
		Size childSize = new(availableSize.Width, double.PositiveInfinity);

		HashSet<Control> kept = [];

		double width = 0.0;

		double viewportTop = _viewport.Top;

		double viewportHeight = _viewport.Height;

		int anchorIndex;

		double anchorY;

		bool isPresenterAnchor = false;

		bool isSeededAnchor = false;

		bool isEndAnchor = false;

		Control? topItem = null;

		(Control Container, double Top)? successor = _successor;

		_successor = null;

		if (_scrollToIndex >= 0 && _scrollToIndex < items.Count)
		{
			anchorIndex = _scrollToIndex;

			anchorY = Math.Clamp(_heights.GetStart(items, anchorIndex) - viewportTop, 0.0, Math.Max(0.0, viewportHeight));
		}
		else if (viewportTop >= TopTolerance
			&& successor is { } taken
			&& _realized.GetIndex(taken.Container) is >= 0 and int successorIndex)
		{
			anchorIndex = successorIndex;

			anchorY = taken.Top - viewportTop;

			// Seeded where the removed anchor was, so that the presenter holds the successor there.
			isSeededAnchor = true;
		}
		else if (FindTopItemToHold(items, viewportTop, viewportHeight) is { } top)
		{
			// The item at the top, not the one nearest to it that the presenter would pick: a group that collapses while
			// the list is scrolled into it stays the item held.
			anchorIndex = _realized.GetIndex(top);

			anchorY = top.Bounds.Top - viewportTop;

			isPresenterAnchor = true;

			topItem = top;
		}
		else
		{
			(anchorIndex, anchorY, isEndAnchor) = EstimateAnchor(items, viewportTop, viewportHeight);

			// A jump has no anchor of the presenter: the panel seeds one where the estimate put it, so that the presenter
			// follows it when the measured heights move it.
			isSeededAnchor = viewportTop >= TopTolerance;
		}

		double Realize(int index)
		{
			Control container = _realized.GetContainer(index) ?? CreateContainer(items[index], index);

			kept.Add(container);

			container.Measure(childSize);

			width = Math.Max(width, container.DesiredSize.Width);

			if (items[index] is { } item)
			{
				_heights.SetHeight(item, container.DesiredSize.Height);
			}

			return container.DesiredSize.Height;
		}

		// The item at the top that shrinks out of view, as a group collapsed while the list is scrolled into it, shows from
		// its start at the top instead; its margins are no part of it on the screen.
		if (topItem is not null && anchorY + Realize(anchorIndex) <= topItem.Margin.Top + topItem.Margin.Bottom)
		{
			anchorY = 0.0;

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

		if (isEndAnchor)
		{
			anchorY = viewportHeight - _realized.GetContainer(anchorIndex)!.DesiredSize.Height;
		}

		double oldAnchorTop = viewportTop + anchorY;

		y = anchorY;

		for (int index = anchorIndex - 1; index >= 0 && y > 0.0; index--)
		{
			y -= Realize(index);
		}

		if (isSeededAnchor && _realized.GetContainer(anchorIndex) is { } seeded)
		{
			seeded.Arrange(new Rect(
				0.0,
				oldAnchorTop,
				availableSize.Width,
				seeded.DesiredSize.Height));

			isPresenterAnchor = true;
		}

		if (FindFocusedContainer() is { } focused)
		{
			_ = Realize(_realized.GetIndex(focused));
		}

		foreach (Control container in _realized.Containers.Where(x => !kept.Contains(x)).ToArray())
		{
			Recycle(container);
		}

		SetAnchor(isPresenterAnchor ? _realized.GetContainer(anchorIndex) : null);

		// The presenter keeps its anchor in place only while it arranges the panel itself, which a layout that keeps the
		// size of the panel does not make it do.
		if (isPresenterAnchor && Math.Abs(_heights.GetStart(items, anchorIndex) - oldAnchorTop) > 0.01)
		{
			InvalidateArrangeUpToPresenter();
		}

		return new Size(
			double.IsInfinity(availableSize.Width) ? width : Math.Min(width, availableSize.Width),
			_heights.GetExtent(items));
	}

	/// <summary>
	/// Takes a container off its item: a spare one stays in the tree, hidden, as showing it again is far cheaper than
	/// adding it back; one without a recycle key leaves the tree.
	/// </summary>
	private void Recycle(Control container)
	{
		if (ReferenceEquals(container, _anchor))
		{
			SetAnchor(null);
		}

		_ = _arranged.Remove(container);

		_realized.Remove(container);

		ItemContainerGenerator!.ClearItemContainer(container);

		if (_pool.TryReturn(container))
		{
			container.SetCurrentValue(IsVisibleProperty, false);
		}
		else
		{
			RemoveInternalChild(container);
		}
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
