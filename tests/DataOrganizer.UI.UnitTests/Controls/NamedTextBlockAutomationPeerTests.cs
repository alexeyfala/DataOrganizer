using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Headless.NUnit;
using AwesomeAssertions;
using DataOrganizer.TestSupport.Common;
using DataOrganizer.UI.Controls;

namespace DataOrganizer.UI.UnitTests.Controls;

/// <summary>
/// Tests of <see cref="NamedTextBlockAutomationPeer" /> type.
/// </summary>
[TestFixture]
internal sealed class NamedTextBlockAutomationPeerTests
{
	#region Methods
	/// <summary>
	/// <see cref="AutomationPeer.GetName" />: a text block with an automation name is known by it, not by its text.
	/// </summary>
	[AvaloniaTest]
	public void GetName_Gives_The_Automation_Name()
	{
		// Arrange
		string name = RandomString.Create(16);

		NamedTextBlock block = new()
		{
			Text = RandomString.Create(16)
		};

		AutomationProperties.SetName(block, name);

		// Act
		string result = ControlAutomationPeer
			.CreatePeerForElement(block)
			.GetName();

		// Assert
		result
			.Should()
			.Be(name);
	}

	/// <summary>
	/// <see cref="AutomationPeer.GetName" />: a text block without an automation name is known by its text.
	/// </summary>
	[AvaloniaTest]
	public void GetName_Without_An_Automation_Name_Is_The_Text()
	{
		// Arrange
		string text = RandomString.Create(16);

		NamedTextBlock block = new()
		{
			Text = text
		};

		// Act
		string result = ControlAutomationPeer
			.CreatePeerForElement(block)
			.GetName();

		// Assert
		result
			.Should()
			.Be(text);
	}
	#endregion
}
