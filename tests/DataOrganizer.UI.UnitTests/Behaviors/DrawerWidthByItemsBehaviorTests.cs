using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Layout;
using AwesomeAssertions;
using DataOrganizer.UI.Behaviors;
using DataOrganizer.UI.Controls;
using DataOrganizer.UI.UnitTests.TestHelpers;
using Material.Styles.Controls;

namespace DataOrganizer.UI.UnitTests.Behaviors;

/// <summary>
/// Tests of <see cref="DrawerWidthByItemsBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class DrawerWidthByItemsBehaviorTests
{
	#region Methods
	/// <summary>
	/// <see cref="DrawerWidthByItemsBehavior" />: once detached, the behavior leaves the width of the drawer as it is.
	/// </summary>
	[AvaloniaTest]
	public void Opening_After_Detach_Keeps_The_Width()
	{
		// Arrange
		NavigationDrawer drawer = new()
		{
			LeftDrawerContent = new StackPanel
			{
				Children =
				{
					new Border
					{
						Width = 150.0
					}
				},
				Orientation = Orientation.Vertical
			},
			LeftDrawerWidth = 320.0
		};

		DrawerWidthByItemsBehavior sut = new();

		sut.Attach(drawer);

		HeadlessWindow.Show(drawer);

		sut.Detach();

		// Act
		drawer.LeftDrawerOpened = true;

		// Assert
		drawer.LeftDrawerWidth
			.Should()
			.Be(320.0);
	}

	/// <summary>
	/// <see cref="DrawerWidthByItemsBehavior" />: the drawer fits a menu item that builds its content only once loaded, as
	/// wide as the same item shown alone.
	/// </summary>
	[AvaloniaTest]
	public void Opening_Fits_An_Item_That_Builds_Its_Content_When_Loaded()
	{
		// Arrange
		const string header = "Clipboard History Seeding";

		FlyoutButton alone = new()
		{
			Header = header,
			HorizontalAlignment = HorizontalAlignment.Left
		};

		HeadlessWindow.Show(alone);

		NavigationDrawer drawer = new()
		{
			LeftDrawerContent = new StackPanel
			{
				Children =
				{
					new FlyoutButton
					{
						Header = header
					}
				},
				Orientation = Orientation.Vertical
			}
		};

		DrawerWidthByItemsBehavior sut = new();

		// Attached before the drawer loads, as the markup attaches it.
		sut.Attach(drawer);

		HeadlessWindow.Show(drawer);

		// Act
		drawer.LeftDrawerOpened = true;

		// Assert
		drawer.LeftDrawerWidth
			.Should()
			.Be(alone.Bounds.Width);
	}

	/// <summary>
	/// <see cref="DrawerWidthByItemsBehavior" />: the drawer takes the width of its widest visible item when it opens.
	/// </summary>
	[AvaloniaTest]
	public void Opening_Gives_The_Drawer_The_Width_Of_The_Widest_Visible_Item()
	{
		// Arrange
		NavigationDrawer drawer = new()
		{
			LeftDrawerContent = new StackPanel
			{
				Children =
				{
					new Border
					{
						Width = 150.0
					},
					new Border
					{
						Width = 210.0
					},
					new Border
					{
						IsVisible = false,
						Width = 400.0
					}
				},
				Orientation = Orientation.Vertical
			}
		};

		DrawerWidthByItemsBehavior sut = new();

		sut.Attach(drawer);

		HeadlessWindow.Show(drawer);

		// Act
		drawer.LeftDrawerOpened = true;

		// Assert
		drawer.LeftDrawerWidth
			.Should()
			.Be(210.0);
	}
	#endregion
}
