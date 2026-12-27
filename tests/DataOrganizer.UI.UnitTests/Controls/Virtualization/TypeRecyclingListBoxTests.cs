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
/// Tests of <see cref="TypeRecyclingListBox" /> type.
/// </summary>
[TestFixture]
internal sealed class TypeRecyclingListBoxTests
{
	#region Methods
	/// <summary>
	/// <see cref="TypeRecyclingListBox.ClearContainerForItemOverride" />: the container of the selected item, reused for
	/// another one, takes no selection there.
	/// </summary>
	[AvaloniaTest]
	public void ClearContainerForItemOverride_Leaves_The_Selection_With_Its_Item()
	{
		// Arrange
		TypeRecyclingListBox sut = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(static () => new HeightCachingVirtualizingPanel()),
			ItemsSource = SizedItemFactory.CreateSizedItems(Enumerable.Repeat(30.0, 100)),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate(),
			SelectedIndex = 5
		};

		HeadlessWindow.Show(
			sut,
			width: 200.0,
			height: 300.0);

		// Act
		sut.ScrollIntoView(99);

		sut.ScrollIntoView(50);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		sut.SelectedIndex
			.Should()
			.Be(5);

		sut.GetRealizedContainers().Where(static x => ((ListBoxItem)x).IsSelected)
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// <see cref="TypeRecyclingListBox" />: the arrows, Home and End move the selection, also to an item not built yet.
	/// </summary>
	[TestCase(PhysicalKey.ArrowDown, 6)]
	[TestCase(PhysicalKey.ArrowUp, 4)]
	[TestCase(PhysicalKey.Home, 0)]
	[TestCase(PhysicalKey.End, 99)]
	[AvaloniaTest]
	public void Key_Moves_The_Selection(PhysicalKey key, int expected)
	{
		// Arrange
		TypeRecyclingListBox sut = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(static () => new HeightCachingVirtualizingPanel()),
			ItemsSource = SizedItemFactory.CreateSizedItems(Enumerable.Repeat(30.0, 100)),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate(),
			SelectedIndex = 5
		};

		Window window = HeadlessWindow.Show(
			sut,
			width: 200.0,
			height: 300.0);

		sut.ContainerFromIndex(5)!.Focus();

		// Act
		window.KeyPressQwerty(key, RawInputModifiers.None);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		sut.SelectedIndex
			.Should()
			.Be(expected);

		sut.ContainerFromIndex(expected)!.IsKeyboardFocusWithin
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="TypeRecyclingListBox.NeedsContainerOverride" />: a container is reused for the items of its type.
	/// </summary>
	[AvaloniaTest]
	public void NeedsContainerOverride_Keys_A_Container_By_The_Type_Of_The_Item()
	{
		// Arrange
		TypeRecyclingListBox sut = new();

		ItemContainerGenerator generator = sut.ItemContainerGenerator;

		// Act
		_ = generator.NeedsContainer(SizedItemFactory.CreateSizedItem(), 0, out object? sizedKey);

		_ = generator.NeedsContainer(new ValueRecord(), 1, out object? recordKey);

		// Assert
		sizedKey
			.Should()
			.Be(typeof(SizedItem));

		recordKey
			.Should()
			.Be(typeof(ValueRecord));
	}
	#endregion
}
