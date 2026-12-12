using Avalonia.Controls;
using Avalonia.Controls.Generators;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Threading;
using AwesomeAssertions;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.UI.Controls.Virtualization;
using DataOrganizer.UI.UnitTests.Controls.Virtualization.TestHelpers.Dto;
using DataOrganizer.UI.UnitTests.Controls.Virtualization.TestHelpers.Factories;
using DataOrganizer.UI.UnitTests.TestHelpers;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Controls.Virtualization;

/// <summary>
/// Tests of <see cref="TypeRecyclingItemsControl" /> type.
/// </summary>
[TestFixture]
internal sealed class TypeRecyclingItemsControlTests
{
	#region Methods
	/// <summary>
	/// <see cref="TypeRecyclingItemsControl" />: the down arrow pressed with the focus inside an item leaves the list where
	/// it is: the containers take no focus, and the items control does not walk the list for one.
	/// </summary>
	[AvaloniaTest]
	public void Down_With_The_Focus_In_An_Item_Leaves_The_List_In_Place()
	{
		// Arrange
		TypeRecyclingItemsControl sut = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(static () => new HeightCachingVirtualizingPanel()),
			ItemsSource = SizedItemFactory.CreateSizedItems(Enumerable.Repeat(30.0, 100)),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = sut
		};

		Window window = HeadlessWindow.Show(
			scrollViewer,
			width: 200.0,
			height: 300.0);

		((ItemViewDecorator)sut.ContainerFromIndex(0)!)
			.Child!
			.Focus();

		// Act
		window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		scrollViewer.Offset.Y
			.Should()
			.Be(0.0);
	}

	/// <summary>
	/// <see cref="TypeRecyclingItemsControl.NeedsContainerOverride" />: every item gets a container, reused for the items of
	/// its type.
	/// </summary>
	[AvaloniaTest]
	public void NeedsContainerOverride_Keys_A_Container_By_The_Type_Of_The_Item()
	{
		// Arrange
		SizedItem sized = SizedItemFactory.CreateSizedItem();

		ValueRecord record = new();

		TypeRecyclingItemsControl sut = new();

		ItemContainerGenerator generator = sut.ItemContainerGenerator;

		// Act
		bool isSizedContained = generator.NeedsContainer(sized, 0, out object? sizedKey);

		bool isRecordContained = generator.NeedsContainer(record, 1, out object? recordKey);

		// Assert
		isSizedContained
			.Should()
			.BeTrue();

		isRecordContained
			.Should()
			.BeTrue();

		sizedKey
			.Should()
			.Be(typeof(SizedItem));

		recordKey
			.Should()
			.Be(typeof(ValueRecord));
	}

	/// <summary>
	/// <see cref="TypeRecyclingItemsControl.PrepareContainerForItemOverride" />: a container reused for another item keeps
	/// the view it built and shows the new item in it.
	/// </summary>
	[AvaloniaTest]
	public void PrepareContainerForItemOverride_Keeps_The_View_Of_A_Reused_Container()
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(10.0, 20.0);

		TypeRecyclingItemsControl sut = new()
		{
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ItemContainerGenerator generator = sut.ItemContainerGenerator;

		ItemViewDecorator container = (ItemViewDecorator)generator.CreateContainer(items[0], 0, typeof(SizedItem));

		generator.PrepareItemContainer(container, items[0], 0);

		Control view = container.Child!;

		generator.ClearItemContainer(container);

		// Act
		generator.PrepareItemContainer(container, items[1], 1);

		// Assert
		container.Child
			.Should()
			.BeSameAs(view);

		view.DataContext
			.Should()
			.BeSameAs(items[1]);
	}
	#endregion
}
