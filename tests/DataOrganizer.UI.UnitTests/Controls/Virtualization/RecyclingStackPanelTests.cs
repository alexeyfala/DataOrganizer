using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using AwesomeAssertions;
using DataOrganizer.UI.Controls.Virtualization;
using DataOrganizer.UI.UnitTests.Controls.Virtualization.TestHelpers.Dto;
using DataOrganizer.UI.UnitTests.Controls.Virtualization.TestHelpers.Factories;
using DataOrganizer.UI.UnitTests.TestHelpers;
using System.Collections.ObjectModel;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Controls.Virtualization;

/// <summary>
/// Tests of <see cref="RecyclingStackPanel" /> type.
/// </summary>
[TestFixture]
internal sealed class RecyclingStackPanelTests
{
	#region Methods
	/// <summary>
	/// <see cref="RecyclingStackPanel.ArrangeOverride" />: each item starts where the items above it end.
	/// </summary>
	[AvaloniaTest]
	public void ArrangeOverride_Places_Each_Item_Below_The_Items_Above()
	{
		// Arrange
		RecyclingStackPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedItems(10.0, 20.0, 30.0),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		// Act
		_ = HeadlessWindow.Show(list);

		// Assert
		double[] tops = [.. Enumerable.Range(0, 3).Select(x => list.ContainerFromIndex(x)!.Bounds.Top)];

		tops
			.Should()
			.Equal(0.0, 10.0, 30.0);
	}

	/// <summary>
	/// <see cref="RecyclingStackPanel.MeasureOverride" />: new items, as a group view that takes another group gets, reuse the
	/// containers of the items gone, and the spares they do not reuse leave the tree.
	/// </summary>
	[AvaloniaTest]
	public void MeasureOverride_Keeps_Only_The_Spares_That_New_Items_Reuse()
	{
		// Arrange
		RecyclingStackPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedItems(10.0, 20.0, 30.0),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		_ = HeadlessWindow.Show(list);

		Control[] built = [.. sut.Children];

		// Act
		list.ItemsSource = SizedItemFactory.CreateSizedItems(40.0);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		sut.Children
			.Should()
			.ContainSingle();

		built
			.Should()
			.Contain(sut.Children[0]);

		sut.Children[0].IsVisible
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="RecyclingStackPanel.MeasureOverride" />: a container reused for an item whose view sets its height deep
	/// inside is measured at that height by the measure that reuses it, not at the height of its old item; the layout
	/// would learn of the change only after the panel and measure the panel again.
	/// </summary>
	[AvaloniaTest]
	public void MeasureOverride_Measures_A_Reused_Container_At_The_Height_Of_Its_New_Item()
	{
		// Arrange
		ObservableCollection<SizedItem> items = [.. SizedItemFactory.CreateSizedItems(20.0, 20.0, 20.0)];

		RecyclingStackPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = items,
			ItemTemplate = SizedItemFactory.CreateNestedSizedItemTemplate()
		};

		_ = HeadlessWindow.Show(list);

		// Removed and inserted in one go, as a record moved inside a group: the new item takes the container of the old one.
		items.RemoveAt(1);

		items.Insert(1, SizedItemFactory.CreateSizedItem(40.0));

		// Act
		sut.Measure(new Size(sut.Bounds.Width, double.PositiveInfinity));

		// Assert
		sut.DesiredSize.Height
			.Should()
			.Be(80.0);
	}

	/// <summary>
	/// <see cref="RecyclingStackPanel.OnItemsChanged" />: the items that stay keep their containers when an item before them
	/// is removed.
	/// </summary>
	[AvaloniaTest]
	public void OnItemsChanged_Keeps_Each_Remaining_Item_In_Its_Container()
	{
		// Arrange
		ObservableCollection<SizedItem> items = [.. SizedItemFactory.CreateSizedItems(10.0, 20.0, 30.0)];

		RecyclingStackPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = items,
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		_ = HeadlessWindow.Show(list);

		Control[] containers = [list.ContainerFromIndex(1)!, list.ContainerFromIndex(2)!];

		// Act
		items.RemoveAt(0);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		Control[] kept = [list.ContainerFromIndex(0)!, list.ContainerFromIndex(1)!];

		kept
			.Should()
			.Equal(containers);
	}

	/// <summary>
	/// <see cref="RecyclingStackPanel.ScrollIntoView" />: an item below the viewport comes into view with its end at the
	/// bottom.
	/// </summary>
	[AvaloniaTest]
	public void ScrollIntoView_Brings_An_Item_Below_Into_View()
	{
		// Arrange
		RecyclingStackPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedItems(Enumerable.Repeat(30.0, 10)),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		_ = HeadlessWindow.Show(
			scrollViewer,
			width: 200.0,
			height: 50.0);

		// Act
		list.ScrollIntoView(8);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		scrollViewer.Offset.Y
			.Should()
			.Be(220.0);
	}
	#endregion
}
