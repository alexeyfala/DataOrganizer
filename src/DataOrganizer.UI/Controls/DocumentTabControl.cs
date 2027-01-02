using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Selection;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using DataOrganizer.UI.Extensions.Views;
using DataOrganizer.UI.Interfaces.Views;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Windows.Input;

namespace DataOrganizer.UI.Controls;

/// <summary>
/// A <see cref="TabControl" /> of documents whose tabs are added, dragged, closed and switched back by Ctrl+Tab.
/// </summary>
internal sealed class DocumentTabControl : TabControl
{
	#region Properties
	/// <summary>
	/// Command that adds a tab; the button after the tabs shows only while it is set.
	/// </summary>
	public ICommand? AddCommand
	{
		get => GetValue(AddCommandProperty);
		set => SetValue(AddCommandProperty, value);
	}

	/// <summary>
	/// Template of the items a place adds at the bottom of the menu of a tab; it gets the item of the tab.
	/// </summary>
	public IDataTemplate? AdditionalMenuItemsTemplate
	{
		get => GetValue(AdditionalMenuItemsTemplateProperty);
		set => SetValue(AdditionalMenuItemsTemplateProperty, value);
	}

	/// <summary>
	/// Command that closes every tab.
	/// </summary>
	public ICommand CloseAllTabsCommand { get; }

	/// <summary>
	/// Command that closes a tab; it gets the item of the tab.
	/// </summary>
	public ICommand? CloseCommand
	{
		get => GetValue(CloseCommandProperty);
		set => SetValue(CloseCommandProperty, value);
	}

	/// <summary>
	/// Command that closes every tab but the one whose item it gets.
	/// </summary>
	public ICommand CloseOtherTabsCommand { get; }

	/// <summary>
	/// Command that closes a group of tabs, the other ones or all, at once; it gets the items of the tabs. Without it every
	/// tab of the group closes by <see cref="CloseCommand" />.
	/// </summary>
	public ICommand? CloseTabsCommand
	{
		get => GetValue(CloseTabsCommandProperty);
		set => SetValue(CloseTabsCommandProperty, value);
	}

	/// <summary>
	/// <c>True</c> when a closed tab takes its document away for good, not only out of sight.
	/// </summary>
	public bool DeletesOnClose
	{
		get => GetValue(DeletesOnCloseProperty);
		set => SetValue(DeletesOnCloseProperty, value);
	}

	/// <summary>
	/// <c>True</c> when a closed tab hands the keyboard focus on to the tab in its place.
	/// </summary>
	public bool HandsFocusOn
	{
		get => GetValue(HandsFocusOnProperty);
		set => SetValue(HandsFocusOnProperty, value);
	}

	/// <summary>
	/// <c>True</c> while the selected tab is in place of a closed one that did not hand the keyboard focus on.
	/// </summary>
	public bool IsFocusWithheld { get; private set; }

	/// <summary>
	/// Item selected before the current one, which Ctrl+Tab goes back to while its tab is open.
	/// </summary>
	public object? PreviousItem
	{
		get => GetValue(PreviousItemProperty);
		set => SetValue(PreviousItemProperty, value);
	}

	/// <summary>
	/// Template of a tab header: the header built by <see cref="ItemsControl.ItemTemplate" /> with the close button.
	/// </summary>
	public IDataTemplate? TabHeaderTemplate
	{
		get => GetValue(TabHeaderTemplateProperty);
		set => SetValue(TabHeaderTemplateProperty, value);
	}

	/// <summary>
	/// Template of the menu of a tab: the items that close the tab or the other ones, <see cref="TabStripMenuTemplate" />,
	/// then <see cref="AdditionalMenuItemsTemplate" />.
	/// </summary>
	public IDataTemplate? TabMenuTemplate
	{
		get => GetValue(TabMenuTemplateProperty);
		set => SetValue(TabMenuTemplateProperty, value);
	}

	/// <summary>
	/// Template of the menu of the free place of the strip: the items that act on all tabs.
	/// </summary>
	public IDataTemplate? TabStripMenuTemplate
	{
		get => GetValue(TabStripMenuTemplateProperty);
		set => SetValue(TabStripMenuTemplateProperty, value);
	}
	#endregion

	#region Styled Properties
	/// <inheritdoc cref="AddCommand" />
	public static readonly StyledProperty<ICommand?> AddCommandProperty = AvaloniaProperty
		.Register<DocumentTabControl, ICommand?>(nameof(AddCommand));

	/// <inheritdoc cref="AdditionalMenuItemsTemplate" />
	public static readonly StyledProperty<IDataTemplate?> AdditionalMenuItemsTemplateProperty = AvaloniaProperty
		.Register<DocumentTabControl, IDataTemplate?>(nameof(AdditionalMenuItemsTemplate));

	/// <inheritdoc cref="CloseCommand" />
	public static readonly StyledProperty<ICommand?> CloseCommandProperty = AvaloniaProperty
		.Register<DocumentTabControl, ICommand?>(nameof(CloseCommand));

	/// <inheritdoc cref="CloseTabsCommand" />
	public static readonly StyledProperty<ICommand?> CloseTabsCommandProperty = AvaloniaProperty
		.Register<DocumentTabControl, ICommand?>(nameof(CloseTabsCommand));

	/// <inheritdoc cref="DeletesOnClose" />
	public static readonly StyledProperty<bool> DeletesOnCloseProperty = AvaloniaProperty
		.Register<DocumentTabControl, bool>(nameof(DeletesOnClose));

	/// <inheritdoc cref="HandsFocusOn" />
	public static readonly StyledProperty<bool> HandsFocusOnProperty = AvaloniaProperty
		.Register<DocumentTabControl, bool>(nameof(HandsFocusOn), defaultValue: true);

	/// <inheritdoc cref="PreviousItem" />
	public static readonly StyledProperty<object?> PreviousItemProperty = AvaloniaProperty
		.Register<DocumentTabControl, object?>(nameof(PreviousItem));

	/// <inheritdoc cref="TabHeaderTemplate" />
	public static readonly StyledProperty<IDataTemplate?> TabHeaderTemplateProperty = AvaloniaProperty
		.Register<DocumentTabControl, IDataTemplate?>(nameof(TabHeaderTemplate));

	/// <inheritdoc cref="TabMenuTemplate" />
	public static readonly StyledProperty<IDataTemplate?> TabMenuTemplateProperty = AvaloniaProperty
		.Register<DocumentTabControl, IDataTemplate?>(nameof(TabMenuTemplate));

	/// <inheritdoc cref="TabStripMenuTemplate" />
	public static readonly StyledProperty<IDataTemplate?> TabStripMenuTemplateProperty = AvaloniaProperty
		.Register<DocumentTabControl, IDataTemplate?>(nameof(TabStripMenuTemplate));
	#endregion

	#region Data
	/// <summary>
	/// Subscription to the removals from <see cref="ItemsControl.ItemsSource" />, replaced with the source.
	/// </summary>
	private readonly SerialDisposable _itemsSubscription = new();

	/// <summary>
	/// Tab the left button was pressed on, which follows the pointer along the row while the button is down.
	/// </summary>
	private TabItem? _draggedTab;

	/// <summary>
	/// Point of <see cref="_draggedTab" /> the pointer grabbed it at.
	/// </summary>
	private Point _grabPoint;

	/// <summary>
	/// Tab the middle button was pressed on.
	/// </summary>
	private TabItem? _middlePressedTab;

	/// <summary>
	/// Item that leaves the items only to come back at once, moved along the row.
	/// </summary>
	private object? _movedItem;

	/// <summary>
	/// Index of the item removed by the last change of the items, or -1.
	/// </summary>
	private int _removedIndex = -1;
	#endregion

	#region Constructors
	/// <summary>
	/// Creates the commands that close tabs, binds Control+Tab and handles the menu and the presses of the tabs.
	/// </summary>
	public DocumentTabControl()
	{
		CloseAllTabsCommand = new RelayCommand(CloseAllTabs);

		CloseOtherTabsCommand = new RelayCommand<object?>(CloseOtherTabs, _ => ItemCount > 1);

		Observable
			.FromEventPattern<NotifyCollectionChangedEventHandler, NotifyCollectionChangedEventArgs>(
				x => ItemsView.CollectionChanged += x,
				x => ItemsView.CollectionChanged -= x)
			.Subscribe(x => ItemsView_CollectionChanged(x.EventArgs));

		// Subscribed after the base class, whose own handler selects the first tab.
		Observable
			.FromEventPattern<EventHandler, EventArgs>(
				x => Selection.LostSelection += x,
				x => Selection.LostSelection -= x)
			.Subscribe(_ => Selection_LostSelection());

		this
			.GetObservable(ContextRequestedEvent)
			.Subscribe(DocumentTabControl_ContextRequested);

		// A tab takes the press of the left button to select itself, so the press comes here already handled.
		this
			.GetObservable(PointerPressedEvent, handledEventsToo: true)
			.Subscribe(DocumentTabControl_PointerPressed);

		KeyBindings.Add(new KeyBinding
		{
			Command = new RelayCommand(SwitchToPreviousTab),
			Gesture = new KeyGesture(Key.Tab, KeyModifiers.Control)
		});
	}
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="InputElement.ContextRequestedEvent" /> handler of the control.
	/// </summary>
	private void DocumentTabControl_ContextRequested(ContextRequestedEventArgs e)
	{
		if (e.Handled)
		{
			return;
		}

		if (GetTabItem(e.Source) is { } tab)
		{
			e.Handled = ShowMenu(tab, TabMenuTemplate);

			return;
		}

		if (!IsOnFreePlaceOfStrip(e))
		{
			return;
		}

		e.Handled = ShowMenu(this, TabStripMenuTemplate);
	}

	/// <summary>
	/// <see cref="InputElement.PointerPressedEvent" /> handler of the control.
	/// </summary>
	private void DocumentTabControl_PointerPressed(PointerPressedEventArgs e)
	{
		// A button of a tab, such as the close one, does not drag the tab.
		if (e.GetCurrentPoint(this).Properties.PointerUpdateKind is not PointerUpdateKind.LeftButtonPressed
			|| e.Source is not Visual source
			|| source.FindAncestorOfType<Button>(includeSelf: true) is not null
			|| GetTabItem(source) is not { } tab)
		{
			return;
		}

		_draggedTab = tab;

		_grabPoint = e.GetPosition(tab);
	}

	/// <summary>
	/// <see cref="INotifyCollectionChanged.CollectionChanged" /> event handler of <see cref="ItemsControl.ItemsView" />.
	/// </summary>
	private void ItemsView_CollectionChanged(NotifyCollectionChangedEventArgs e)
	{
		_removedIndex = e.Action == NotifyCollectionChangedAction.Remove
			? e.OldStartingIndex
			: -1;
	}

	/// <summary>
	/// <see cref="ISelectionModel.LostSelection" /> event handler of <see cref="SelectingItemsControl.Selection" />.
	/// </summary>
	private void Selection_LostSelection()
	{
		int removedIndex = _removedIndex;

		_removedIndex = -1;

		// A closed tab gives way to its right neighbour, or to the left one at the end of the row.
		if (removedIndex < 0 || ItemCount <= 0)
		{
			return;
		}

		SelectedIndex = Math.Min(removedIndex, ItemCount - 1);
	}
	#endregion

	#region Methods
	/// <summary>
	/// Takes the views of all tabs out of the cache of the template that builds them.
	/// </summary>
	public void ForgetViews()
	{
		foreach (object? item in ItemsView)
		{
			ForgetView(item);
		}
	}

	/// <inheritdoc />
	protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
	{
		base.OnAttachedToVisualTree(e);

		// Back in the tree, the control follows the removals of its tabs again.
		FollowRemovals(ItemsSource as INotifyCollectionChanged);
	}

	/// <inheritdoc />
	protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
	{
		base.OnDetachedFromVisualTree(e);

		// The tabs end with the window, and the views kept for them go with it;
		// so the control lets the collection of its tabs go.
		ForgetViews();

		_itemsSubscription.Disposable = null;
	}

	/// <inheritdoc />
	protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
	{
		base.OnPointerCaptureLost(e);

		// The pointer lets the tab go with its button, or when anything else takes it.
		_draggedTab = null;
	}

	/// <inheritdoc />
	protected override void OnPointerMoved(PointerEventArgs e)
	{
		base.OnPointerMoved(e);

		if (_draggedTab is not { } tab
			|| ItemsPanelRoot is not { } panel
			|| ItemsSource is not IList { IsFixedSize: false } items)
		{
			return;
		}

		// Where the tab would stand if it followed the pointer.
		double left = e.GetPosition(panel).X - _grabPoint.X;

		MoveNeighbours(items, tab, left);
	}

	/// <inheritdoc />
	protected override void OnPointerPressed(PointerPressedEventArgs e)
	{
		base.OnPointerPressed(e);

		_middlePressedTab = e.GetCurrentPoint(this).Properties.PointerUpdateKind
			is PointerUpdateKind.MiddleButtonPressed
			? GetTabItem(e.Source)
			: null;
	}

	/// <inheritdoc />
	protected override void OnPointerReleased(PointerReleasedEventArgs e)
	{
		base.OnPointerReleased(e);

		TabItem? pressedTab = _middlePressedTab;

		_middlePressedTab = null;

		// The press and the release both have to happen on the same tab.
		if (pressedTab is null
			|| e.InitialPressMouseButton is not MouseButton.Middle
			|| !ReferenceEquals(GetTabItem(e.Source), pressedTab))
		{
			return;
		}

		if (pressedTab.DataContext is not { } item
			|| CloseCommand is not { } command
			|| !command.CanExecute(item))
		{
			return;
		}

		command.Execute(item);

		e.Handled = true;
	}

	/// <inheritdoc />
	protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
	{
		base.OnPropertyChanged(change);

		if (change.Property == ItemsSourceProperty)
		{
			FollowRemovals(change.GetNewValue<IEnumerable?>() as INotifyCollectionChanged);

			return;
		}

		if (change.Property != SelectedItemProperty)
		{
			return;
		}

		object? oldItem = change.OldValue;

		bool isOldTabOpen = ItemsView.Contains(oldItem);

		// A closed tab is no way back. Selections made before the tabs show belong to their loading, so they keep the
		// item set from outside.
		if (ItemsPanelRoot is not null && isOldTabOpen)
		{
			SetCurrentValue(PreviousItemProperty, oldItem);
		}

		// Only the tab in place of the closed one goes without the focus, not a tab selected later.
		IsFocusWithheld = !HandsFocusOn && oldItem is not null && !isOldTabOpen;

		// Keeps Ctrl+Tab at hand after a tab is selected, such as a newly opened one; posted, so it sees the focus after
		// the content of the old tab has left.
		Dispatcher
			.UIThread
			.Post(FocusSelectedTab, DispatcherPriority.Loaded);
	}

	/// <inheritdoc />
	protected override void PrepareContainerForItemOverride(
		Control element,
		object? item,
		int index)
	{
		base.PrepareContainerForItemOverride(element, item, index);

		if (element is not TabItem tabItem || TabHeaderTemplate is not { } template)
		{
			return;
		}

		tabItem.HeaderTemplate = template;
	}

	/// <inheritdoc />
	protected override bool ShouldTriggerSelection(Visual selectable, PointerEventArgs eventArgs)
	{
		// A context menu always acts on the tab it was invoked from.
		return base.ShouldTriggerSelection(selectable, eventArgs)
		|| (eventArgs.Properties.PointerUpdateKind is PointerUpdateKind.RightButtonPressed
			&& ItemSelectionEventTriggers.ShouldTriggerSelection(selectable, eventArgs));
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Opens at the pointer a menu built from <paramref name="template" /> for <paramref name="target" />; <c>false</c>
	/// when there is no template.
	/// </summary>
	private static bool ShowMenu(Control target, IDataTemplate? template)
	{
		if (template is null)
		{
			return false;
		}

		new LazyMenuFlyout
		{
			MenuTemplate = template
		}.ShowAt(target, showAtPointer: true);

		return true;
	}

	/// <summary>
	/// Closes every tab.
	/// </summary>
	private void CloseAllTabs() => CloseTabs(ItemsView);

	/// <summary>
	/// Closes every tab but the one of <paramref name="item" />.
	/// </summary>
	private void CloseOtherTabs(object? item) => CloseTabs(ItemsView.Where(x => !ReferenceEquals(x, item)));

	/// <summary>
	/// Closes the tabs of <paramref name="items" /> by <see cref="CloseTabsCommand" /> at once, or by
	/// <see cref="CloseCommand" /> one by one.
	/// </summary>
	private void CloseTabs(IEnumerable<object?> items)
	{
		// Each close changes the items, so the commands get a copy.
		object?[] group = [.. items];

		if (CloseTabsCommand is { } groupCommand)
		{
			if (groupCommand.CanExecute(group))
			{
				groupCommand.Execute(group);
			}

			return;
		}

		if (CloseCommand is not { } command)
		{
			return;
		}

		foreach (object? item in group)
		{
			if (!command.CanExecute(item))
			{
				continue;
			}

			command.Execute(item);
		}
	}

	/// <summary>
	/// Moves the keyboard focus to the selected tab while the tabs may take it.
	/// </summary>
	private void FocusSelectedTab()
	{
		if (SelectedItem is not { } item
			|| ContainerFromItem(item) is not { } tab
			|| !this.CanTakeFocus(fromElsewhere: false))
		{
			return;
		}

		tab.Focus();
	}

	/// <summary>
	/// Forgets the view of an item removed from <paramref name="items" />, but for one moved along the row.
	/// </summary>
	private void FollowRemovals(INotifyCollectionChanged? items)
	{
		// Subscribed after the base class, so a view goes once its tab has given way and the content shows it no more.
		_itemsSubscription.Disposable = items is null
			? null
			: Observable
				.FromEventPattern<NotifyCollectionChangedEventHandler, NotifyCollectionChangedEventArgs>(
					x => items.CollectionChanged += x,
					x => items.CollectionChanged -= x)
				.Where(static x => x.EventArgs.Action is NotifyCollectionChangedAction.Remove)
				.SelectMany(static x => x.EventArgs.OldItems!.Cast<object?>())
				.Where(x => !ReferenceEquals(x, _movedItem))
				.Subscribe(ForgetView);
	}

	/// <summary>
	/// Takes the view of an item out of the cache of the template that builds it, where that template keeps one.
	/// </summary>
	private void ForgetView(object? item)
	{
		if (item is null || this.FindDataTemplate(item, ContentTemplate) is not IViewCache cache)
		{
			return;
		}

		cache.Remove(item);
	}

	/// <summary>
	/// Finds the tab of this control the event source belongs to.
	/// </summary>
	private TabItem? GetTabItem(object? source)
	{
		if (source is not Visual visual
			|| visual.FindAncestorOfType<TabItem>(includeSelf: true) is not { } tabItem)
		{
			return null;
		}

		return ReferenceEquals(tabItem.FindAncestorOfType<TabControl>(), this)
			? tabItem
			: null;
	}

	/// <summary>
	/// Whether the pointer that asks for a menu stands level with the tabs and off a button, as on the free place of the
	/// strip.
	/// </summary>
	private bool IsOnFreePlaceOfStrip(ContextRequestedEventArgs e)
	{
		// The background of the control takes the clicks in the gaps of the content too, so the strip is told by the
		// height of the row of tabs.
		return e.Source is Visual source
			&& source.FindAncestorOfType<Button>(includeSelf: true) is null
			&& ItemsPanelRoot is { } row
			&& e.TryGetPosition(row, out Point point)
			&& point.Y >= 0.0
			&& point.Y < row.Bounds.Height;
	}

	/// <summary>
	/// Moves the item at <paramref name="oldIndex" /> of a list to <paramref name="newIndex" />.
	/// </summary>
	private void MoveItem(
		IList items,
		int oldIndex,
		int newIndex)
	{
		object? item = items[oldIndex];

		// The item comes back at once, so its view stays.
		_movedItem = item;

		items.RemoveAt(oldIndex);

		items.Insert(newIndex, item);

		_movedItem = null;
	}

	/// <summary>
	/// Moves the neighbours of a dragged tab across it while the tab, standing at <paramref name="left" />, goes over
	/// their middles; the dragged tab itself stays in the items, so it keeps its selection and container.
	/// </summary>
	private void MoveNeighbours(
		IList items,
		TabItem tab,
		double left)
	{
		int index = IndexFromContainer(tab);

		if (index < 0)
		{
			return;
		}

		// A moved neighbour gets a new container, which has no place in the row until the row is laid out.
		while (ContainerFromIndex(index + 1) is { } next && left + tab.Bounds.Width > next.Bounds.Center.X)
		{
			MoveItem(items, index + 1, index);

			index++;

			UpdateLayout();
		}

		while (ContainerFromIndex(index - 1) is { } previous && left < previous.Bounds.Center.X)
		{
			MoveItem(items, index - 1, index);

			index--;

			UpdateLayout();
		}
	}

	/// <summary>
	/// Selects the tab of <see cref="PreviousItem" />, while it is open.
	/// </summary>
	private void SwitchToPreviousTab()
	{
		if (PreviousItem is not { } item || !ItemsView.Contains(item))
		{
			return;
		}

		SelectedItem = item;
	}
	#endregion
}
