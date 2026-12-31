using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using AwesomeAssertions;
using DataOrganizer.UI.Helpers.Views;
using DataOrganizer.UI.UnitTests.TestHelpers;

namespace DataOrganizer.UI.UnitTests.Helpers.Views;

/// <summary>
/// Tests of <see cref="InputSourceHelper" /> type.
/// </summary>
[TestFixture]
internal sealed class InputSourceHelperTests
{
	#region Methods
	/// <summary>
	/// <see cref="InputSourceHelper.IsFromVisualSubtree" />: input from the content of a popup opened inside the element does
	/// not come from the element, though it passes through it.
	/// </summary>
	[AvaloniaTest]
	public void IsFromVisualSubtree_Leaves_Out_A_Popup_Of_The_Element()
	{
		// Arrange
		Border content = new();

		Popup popup = new()
		{
			Child = content
		};

		Panel element = new()
		{
			Children =
			{
				popup
			}
		};

		HeadlessWindow.Show(element);

		popup.Open();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		bool result = InputSourceHelper.IsFromVisualSubtree(element, content);

		// Assert
		result
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="InputSourceHelper.IsFromVisualSubtree" />: a source that is no element of the screen comes from no element.
	/// </summary>
	[AvaloniaTest]
	public void IsFromVisualSubtree_Leaves_Out_A_Source_That_Is_No_Visual()
	{
		// Arrange
		Border element = new();

		// Act
		bool result = InputSourceHelper.IsFromVisualSubtree(element, new object());

		// Assert
		result
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="InputSourceHelper.IsFromVisualSubtree" />: input from the element itself or from an element inside it comes
	/// from the element.
	/// </summary>
	[AvaloniaTest]
	public void IsFromVisualSubtree_Takes_The_Element_And_What_Lies_In_It([Values] bool isElement)
	{
		// Arrange
		Border inner = new();

		Border element = new()
		{
			Child = inner
		};

		// Act
		bool result = InputSourceHelper.IsFromVisualSubtree(element, isElement ? element : inner);

		// Assert
		result
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="InputSourceHelper.IsOnButton" />: only the content of a button or of a link inside the element lies on one, not
	/// the element itself nor a button around it.
	/// </summary>
	[AvaloniaTest]
	public void IsOnButton_Finds_The_Buttons_Inside_The_Element()
	{
		// Arrange
		Border inButton = new();

		Border inLink = new();

		Border beside = new();

		StackPanel element = new()
		{
			Children =
			{
				new Button
				{
					Content = inButton
				},
				new HyperlinkButton
				{
					Content = inLink
				},
				beside
			}
		};

		HeadlessWindow.Show(new Button
		{
			Content = element
		});

		// Act
		bool[] results =
		[
			InputSourceHelper.IsOnButton(element, inButton),
			InputSourceHelper.IsOnButton(element, inLink),
			InputSourceHelper.IsOnButton(element, beside)
		];

		// Assert
		results
			.Should()
			.Equal(true, true, false);
	}
	#endregion
}
