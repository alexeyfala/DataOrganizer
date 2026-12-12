using Avalonia.Controls;
using Avalonia.Controls.Generators;
using Avalonia.Headless.NUnit;
using AwesomeAssertions;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.UI.Controls.Virtualization;
using DataOrganizer.UI.UnitTests.Controls.Virtualization.TestHelpers.Dto;
using DataOrganizer.UI.UnitTests.Controls.Virtualization.TestHelpers.Factories;

namespace DataOrganizer.UI.UnitTests.Controls.Virtualization;

/// <summary>
/// Tests of <see cref="TypeRecyclingItemsControl" /> type.
/// </summary>
[TestFixture]
internal sealed class TypeRecyclingItemsControlTests
{
	#region Methods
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
