using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.VisualTree;
using AwesomeAssertions;
using DataOrganizer.UI.UnitTests.Guards.TestHelpers.Dto;
using DataOrganizer.UI.UnitTests.TestHelpers;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Guards;

/// <summary>
/// Guards that the arrows of a button spinner are named for UI Automation by tips of their own.
/// </summary>
[TestFixture]
internal sealed class ButtonSpinnerAutomationTests
{
	#region Methods
	/// <summary>
	/// The two arrows of a button spinner, which both themes name by the type of their content, are named by their tips,
	/// and the names differ.
	/// </summary>
	[AvaloniaTest]
	public void Arrows_Are_Named_By_Tips_Of_Their_Own([Values] bool isFluent)
	{
		// Arrange
		ButtonSpinner spinner = new();

		Panel panel = new()
		{
			Children =
			{
				spinner
			}
		};

		// The console takes the Fluent theme; the editor toolbar keeps the theme of the application.
		if (isFluent)
		{
			HeadlessWindow.ShowInFluentTheme(panel);
		}
		else
		{
			HeadlessWindow.Show(panel);
		}

		// Act
		AutomationLabel[] result =
		[
			.. spinner
				.GetVisualDescendants()
				.OfType<RepeatButton>()
				.Select(static x => new AutomationLabel(ControlAutomationPeer.CreatePeerForElement(x).GetName(), ToolTip.GetTip(x)))
		];

		// Assert
		result
			.Should()
			.HaveCount(2)
			.And
			.AllSatisfy(static x => x.Name.Should().NotBeNullOrEmpty().And.Be(x.Tip as string));

		result.Select(static x => x.Name)
			.Should()
			.OnlyHaveUniqueItems();
	}
	#endregion
}
