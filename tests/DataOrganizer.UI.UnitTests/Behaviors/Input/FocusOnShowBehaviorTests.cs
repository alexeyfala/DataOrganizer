using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using DataOrganizer.UI.Behaviors.Input;
using DataOrganizer.UI.Controls;
using DataOrganizer.UI.UnitTests.TestHelpers;
using System.Collections.ObjectModel;

namespace DataOrganizer.UI.UnitTests.Behaviors.Input;

/// <summary>
/// Tests of <see cref="FocusOnShowBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class FocusOnShowBehaviorTests
{
	#region Methods
	/// <summary>
	/// <see cref="FocusOnShowBehavior" />: shown again while the focus is elsewhere in the window, as when a file is closed
	/// from the tree, the element leaves the focus there.
	/// </summary>
	[AvaloniaTest]
	public void OnLoaded_Again_Leaves_The_Focus_Outside_The_Tabs()
	{
		// Arrange
		Border element = new()
		{
			Focusable = true
		};

		Interaction
			.GetBehaviors(element)
			.Add(new FocusOnShowBehavior());

		TextBox outside = new();

		TabControl tabs = new()
		{
			Items =
			{
				new TabItem
				{
					Content = element
				},
				new TabItem()
			}
		};

		HeadlessWindow.Show(new DockPanel
		{
			Children =
			{
				outside,
				tabs
			}
		});

		tabs.SelectedIndex = 1;

		Dispatcher
			.UIThread
			.RunJobs();

		outside.Focus();

		// Act
		tabs.SelectedIndex = 0;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		outside.IsFocused
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="FocusOnShowBehavior" />: shown again, the element takes the focus even when the tabs move it to their
	/// header after the element is loaded.
	/// </summary>
	[AvaloniaTest]
	public void OnLoaded_Again_Takes_The_Focus_After_The_Tabs_Move_It_To_The_Header()
	{
		// Arrange
		Border element = new()
		{
			Focusable = true
		};

		Interaction
			.GetBehaviors(element)
			.Add(new FocusOnShowBehavior());

		TabItem tab = new()
		{
			Content = element
		};

		TabControl tabs = new()
		{
			Items =
			{
				tab,
				new TabItem()
			}
		};

		HeadlessWindow.Show(tabs);

		tabs.SelectedIndex = 1;

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		tabs.SelectedIndex = 0;

		// Queued after the loading of the element, which the switch has queued already.
		Dispatcher
			.UIThread
			.Post(() => tab.Focus(), DispatcherPriority.Loaded);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		element.IsFocused
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="FocusOnShowBehavior" />: shown again outside any tabs while nothing has the focus, as after the element
	/// with it has left the window, the element takes it.
	/// </summary>
	[AvaloniaTest]
	public void OnLoaded_Again_Takes_The_Focus_From_Nowhere()
	{
		// Arrange
		Border element = new()
		{
			Focusable = true
		};

		Interaction
			.GetBehaviors(element)
			.Add(new FocusOnShowBehavior());

		DockPanel panel = new()
		{
			Children =
			{
				element
			}
		};

		HeadlessWindow.Show(panel);

		// The element with the focus leaves, so nothing has it.
		_ = panel.Children.Remove(element);

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		panel
			.Children
			.Add(element);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		element.IsFocused
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="FocusOnShowBehavior" />: shown again while the header of its tab has the focus, as after a click on it,
	/// the element takes the focus.
	/// </summary>
	[AvaloniaTest]
	public void OnLoaded_Again_Takes_The_Focus_From_The_Header_Of_Its_Tab()
	{
		// Arrange
		Border element = new()
		{
			Focusable = true
		};

		Interaction
			.GetBehaviors(element)
			.Add(new FocusOnShowBehavior());

		TabItem tab = new()
		{
			Content = element
		};

		TabControl tabs = new()
		{
			Items =
			{
				tab,
				new TabItem()
			}
		};

		HeadlessWindow.Show(tabs);

		tabs.SelectedIndex = 1;

		Dispatcher
			.UIThread
			.RunJobs();

		tab.Focus();

		// Act
		tabs.SelectedIndex = 0;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		element.IsFocused
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="FocusOnShowBehavior" />: shown the first time in place of a closed tab that does not hand the focus on,
	/// the element leaves the focus nowhere.
	/// </summary>
	[AvaloniaTest]
	public void OnLoaded_Leaves_The_Focus_Nowhere_In_Place_Of_A_Closed_Tab()
	{
		// Arrange
		const string closed = "closed";

		Border element = new()
		{
			Focusable = true
		};

		Interaction
			.GetBehaviors(element)
			.Add(new FocusOnShowBehavior());

		ObservableCollection<string> items = [closed, "shown"];

		Window window = HeadlessWindow.Show(new DocumentTabControl
		{
			ContentTemplate = new FuncDataTemplate<string>((x, _) => x == closed ? new Border() : element),
			HandsFocusOn = false,
			ItemsSource = items
		});

		// Act
		items.Remove(closed);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		window.FocusManager.GetFocusedElement()
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="FocusOnShowBehavior" />: shown the first time, as an editor that has just opened, the element takes the
	/// focus from elsewhere in the window.
	/// </summary>
	[AvaloniaTest]
	public void OnLoaded_Takes_The_Focus_From_Elsewhere_The_First_Time()
	{
		// Arrange
		Border element = new()
		{
			Focusable = true
		};

		Interaction
			.GetBehaviors(element)
			.Add(new FocusOnShowBehavior());

		TextBox outside = new();

		DockPanel panel = new()
		{
			Children =
			{
				outside
			}
		};

		HeadlessWindow.Show(panel);

		outside.Focus();

		// Act
		panel
			.Children
			.Add(element);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		element.IsFocused
			.Should()
			.BeTrue();
	}
	#endregion
}
