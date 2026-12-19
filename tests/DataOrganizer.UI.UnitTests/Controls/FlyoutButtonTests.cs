using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless.NUnit;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AwesomeAssertions;
using DataOrganizer.UI.Controls;
using DataOrganizer.UI.UnitTests.TestHelpers;
using Material.Icons;
using Material.Icons.Avalonia;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Controls;

/// <summary>
/// Tests of <see cref="FlyoutButton" /> type.
/// </summary>
[TestFixture]
internal sealed class FlyoutButtonTests
{
	#region Methods
	/// <summary>
	/// <see cref="FlyoutButton" />: a click closes the flyout the button sits in, though no control owns the flyout.
	/// </summary>
	[AvaloniaTest]
	public void Click_Closes_A_Flyout_Shown_At_A_Control()
	{
		// Arrange
		FlyoutButton sut = new()
		{
			Header = "Item"
		};

		LazyMenuFlyout menu = new()
		{
			MenuTemplate = new FuncDataTemplate<object>((_, _) => sut)
		};

		Border target = new();

		Window window = HeadlessWindow.Show(target);

		menu.ShowAt(target);

		Dispatcher
			.UIThread
			.RunJobs();

		Point point = window.CenterOf(sut);

		// Act
		window.Click(point);

		// Assert
		menu.IsOpen
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="FlyoutButton" />: a click closes the context flyout the button sits in.
	/// </summary>
	[AvaloniaTest]
	public void Click_Closes_The_Context_Flyout_Of_A_Control()
	{
		// Arrange
		FlyoutButton sut = new()
		{
			Header = "Item"
		};

		LazyMenuFlyout menu = new()
		{
			MenuTemplate = new FuncDataTemplate<object>((_, _) => sut)
		};

		Border target = new()
		{
			ContextFlyout = menu
		};

		Window window = HeadlessWindow.Show(target);

		menu.ShowAt(target);

		Dispatcher
			.UIThread
			.RunJobs();

		Point point = window.CenterOf(sut);

		// Act
		window.Click(point);

		// Assert
		menu.IsOpen
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="FlyoutButton" />: a click on an item of a submenu closes the submenu and the menu above it.
	/// </summary>
	[AvaloniaTest]
	public void Click_In_A_Submenu_Closes_Every_Menu()
	{
		// Arrange
		FlyoutButton sut = new()
		{
			Header = "Item"
		};

		LazyMenuFlyout submenu = new()
		{
			MenuTemplate = new FuncDataTemplate<object>((_, _) => sut)
		};

		FlyoutButton opener = new()
		{
			Flyout = submenu,
			Header = "More"
		};

		LazyMenuFlyout menu = new()
		{
			MenuTemplate = new FuncDataTemplate<object>((_, _) => opener)
		};

		Border target = new();

		Window window = HeadlessWindow.Show(target);

		menu.ShowAt(target);

		Dispatcher
			.UIThread
			.RunJobs();

		window.Click(window.CenterOf(opener));

		Dispatcher
			.UIThread
			.RunJobs();

		Point point = window.CenterOf(sut);

		// Act
		window.Click(point);

		// Assert
		submenu.IsOpen
			.Should()
			.BeFalse();

		menu.IsOpen
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="FlyoutButton" />: a click leaves open a popup that is not a flyout.
	/// </summary>
	[AvaloniaTest]
	public void Click_Keeps_A_Popup_Open()
	{
		// Arrange
		FlyoutButton sut = new()
		{
			Header = "Item"
		};

		Popup popup = new()
		{
			Child = sut
		};

		Window window = HeadlessWindow.Show(new Panel
		{
			Children =
			{
				popup
			}
		});

		popup.Open();

		Dispatcher
			.UIThread
			.RunJobs();

		Point point = window.CenterOf(sut);

		// Act
		window.Click(point);

		// Assert
		popup.IsOpen
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="FlyoutButton" />: a click on a button that opens a submenu leaves the menu open.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_A_Button_With_A_Submenu_Keeps_The_Menu_Open()
	{
		// Arrange
		FlyoutButton sut = new()
		{
			Flyout = new LazyMenuFlyout
			{
				MenuTemplate = new FuncDataTemplate<object>((_, _) => new FlyoutButton
				{
					Header = "Item"
				})
			},
			Header = "More"
		};

		LazyMenuFlyout menu = new()
		{
			MenuTemplate = new FuncDataTemplate<object>((_, _) => sut)
		};

		Border target = new();

		Window window = HeadlessWindow.Show(target);

		menu.ShowAt(target);

		Dispatcher
			.UIThread
			.RunJobs();

		Point point = window.CenterOf(sut);

		// Act
		window.Click(point);

		// Assert
		menu.IsOpen
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="FlyoutButton" />: the first click on a button that opens a submenu opens it.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_A_Button_With_A_Submenu_Opens_The_Submenu()
	{
		// Arrange
		LazyMenuFlyout submenu = new()
		{
			MenuTemplate = new FuncDataTemplate<object>((_, _) => new FlyoutButton
			{
				Header = "Item"
			})
		};

		FlyoutButton sut = new()
		{
			Flyout = submenu,
			Header = "More"
		};

		LazyMenuFlyout menu = new()
		{
			MenuTemplate = new FuncDataTemplate<object>((_, _) => sut)
		};

		Border target = new();

		Window window = HeadlessWindow.Show(target);

		menu.ShowAt(target);

		Dispatcher
			.UIThread
			.RunJobs();

		Point point = window.CenterOf(sut);

		// Act
		window.Click(point);

		// Assert
		submenu.IsOpen
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="FlyoutButton()" />: the button drops the margin that an element with spaced buttons gives its buttons,
	/// so the rows of a menu opened from a toolbar stay together.
	/// </summary>
	[AvaloniaTest]
	public void Constructor_Clears_The_Margin_Of_Spaced_Buttons()
	{
		// Arrange
		Border host = new()
		{
			Classes =
			{
				"SpacedButtonsStyle"
			}
		};

		HeadlessWindow.Show(host);

		// Act
		FlyoutButton sut = new()
		{
			Header = "Item"
		};

		host.Child = sut;

		// Assert
		sut.Margin
			.Should()
			.Be(default(Thickness));
	}

	/// <summary>
	/// <see cref="FlyoutButton()" />: the button takes the flat theme of the menu item style of the app, wherever it
	/// stands.
	/// </summary>
	[AvaloniaTest]
	public void Constructor_Gives_The_Button_The_Theme_Of_A_Menu_Item()
	{
		// Arrange
		Border host = new();

		HeadlessWindow.Show(host);

		object? flatTheme = host.FindResource("MaterialFlatButton");

		// Act
		FlyoutButton sut = new()
		{
			Header = "Item"
		};

		host.Child = sut;

		// Assert
		sut.Theme
			.Should()
			.BeSameAs(flatTheme);
	}

	/// <summary>
	/// <see cref="FlyoutButton.Gesture" />: a button without a header shows the keys in its tip, after the tip text.
	/// </summary>
	[AvaloniaTest]
	public void Gesture_Joins_The_Tip_Of_A_Button_Without_A_Header()
	{
		// Arrange
		FlyoutButton sut = new()
		{
			Content = "X",
			Gesture = "Ctrl+X"
		};

		ToolTip.SetTip(sut, "Cut");

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		ToolTip.GetTip(sut)
			.Should()
			.Be("Cut (Ctrl+X)");
	}

	/// <summary>
	/// <see cref="FlyoutButton.Gesture" />: the keys of the rows of a menu stand in one column at its right edge,
	/// whatever the length of the headers.
	/// </summary>
	[AvaloniaTest]
	public void Gesture_Lines_Up_At_The_Right_Edge()
	{
		// Arrange
		FlyoutButton shortRow = new()
		{
			Gesture = "F2",
			Header = "Next",
			Icon = MaterialIconKind.ArrowDown
		};

		FlyoutButton longRow = new()
		{
			Gesture = "Ctrl+Shift+U",
			Header = "A much longer header",
			Icon = MaterialIconKind.Magnify
		};

		// Act
		HeadlessWindow.Show(new StackPanel
		{
			Orientation = Orientation.Vertical,
			Children =
			{
				shortRow,
				longRow
			}
		});

		// Assert
		GetKeysRight(shortRow)
			.Should()
			.BeApproximately(GetKeysRight(longRow), 1.0);
	}

	/// <summary>
	/// <see cref="FlyoutButton.Icon" />: a button shows its header with the icon, or the header alone without one.
	/// </summary>
	[AvaloniaTest]
	public void Icon_Is_Shown_With_The_Header_Only_When_Set([Values] bool hasIcon)
	{
		// Arrange
		FlyoutButton sut = new()
		{
			Header = "Item",
			Icon = hasIcon ? MaterialIconKind.Plus : null
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		Visual[] shown = [.. sut.GetVisualDescendants()];

		shown.OfType<MaterialIcon>()
			.Should()
			.HaveCount(hasIcon ? 1 : 0);

		shown.OfType<TextBlock>().Where(static x => x.Text == "Item")
			.Should()
			.HaveCount(1);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the right edge of the keys of a button in its own coordinates.
	/// </summary>
	private static double GetKeysRight(FlyoutButton button)
	{
		TextBlock keys = button
			.GetVisualDescendants()
			.OfType<TextBlock>()
			.Single(x => x.Text == button.Gesture);

		return keys.TranslatePoint(new(keys.Bounds.Width, 0.0), button)?.X ?? 0.0;
	}
	#endregion
}
