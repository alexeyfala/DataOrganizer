using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using AwesomeAssertions;
using DataOrganizer.UI.Controls;
using System.Collections.Generic;

namespace DataOrganizer.UI.UnitTests.Controls;

/// <summary>
/// Tests of <see cref="SecretTextBoxAutomationPeer" /> type.
/// </summary>
[TestFixture]
internal sealed class SecretTextBoxAutomationPeerTests
{
	#region Data
	/// <summary>
	/// Text of the boxes of the tests.
	/// </summary>
	private const string Text = "Password1!";
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="AutomationPeer.IsPassword" />: a box is a password box only while it hides its text.
	/// </summary>
	[AvaloniaTest]
	[TestCase(true, false, true)]
	[TestCase(true, true, false)]
	[TestCase(false, false, false)]
	public void IsPassword_Holds_Only_While_The_Text_Is_Hidden(
		bool isMasked,
		bool isRevealed,
		bool expected)
	{
		// Arrange
		SecretTextBox box = new()
		{
			PasswordChar = isMasked ? '*' : default,
			RevealPassword = isRevealed
		};

		AutomationPeer sut = ControlAutomationPeer.CreatePeerForElement(box);

		// Act
		bool isPassword = sut.IsPassword();

		// Assert
		isPassword
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="SecretTextBoxAutomationPeer.OwnerPropertyChanged" />: a change of a masked text raises no change of the
	/// value, and a change of an open text does.
	/// </summary>
	[AvaloniaTest]
	public void OwnerPropertyChanged_Of_A_Masked_Box_Carries_No_Text([Values] bool isMasked)
	{
		// Arrange
		List<AutomationPropertyChangedEventArgs> changes = [];

		SecretTextBox box = new()
		{
			PasswordChar = isMasked ? '*' : default
		};

		AutomationPeer sut = ControlAutomationPeer.CreatePeerForElement(box);

		sut.PropertyChanged += (_, e) => changes.Add(e);

		// Act
		box.Text = Text;

		// Assert
		changes
			.Should()
			.HaveCount(isMasked ? 0 : 1);
	}

	/// <summary>
	/// <see cref="SecretTextBoxAutomationPeer.OwnerPropertyChanged" />: opening the eye of a masked box raises the change of
	/// <see cref="AutomationElementIdentifiers.IsPasswordProperty" /> from true to false.
	/// </summary>
	[AvaloniaTest]
	public void OwnerPropertyChanged_Of_The_Eye_Raises_The_Change_Of_IsPassword()
	{
		// Arrange
		List<AutomationPropertyChangedEventArgs> changes = [];

		SecretTextBox box = new()
		{
			PasswordChar = '*',
			Text = Text
		};

		AutomationPeer sut = ControlAutomationPeer.CreatePeerForElement(box);

		sut.PropertyChanged += (_, e) => changes.Add(e);

		// Act
		box.RevealPassword = true;

		// Assert
		changes
			.Should()
			.ContainSingle(x => x.Property == AutomationElementIdentifiers.IsPasswordProperty)
			.Which
			.Should()
			.BeEquivalentTo(new
			{
				OldValue = true,
				NewValue = false
			});
	}

	/// <summary>
	/// <see cref="IValueProvider.SetValue" />: a new value is written into a masked box.
	/// </summary>
	[AvaloniaTest]
	public void SetValue_Writes_The_Text_Of_A_Masked_Box()
	{
		// Arrange
		SecretTextBox box = new()
		{
			PasswordChar = '*'
		};

		IValueProvider sut = ControlAutomationPeer
			.CreatePeerForElement(box)
			.GetProvider<IValueProvider>()!;

		// Act
		sut.SetValue(Text);

		// Assert
		box.Text
			.Should()
			.Be(Text);
	}

	/// <summary>
	/// <see cref="TemplatedControl.Template" />: a shown box takes the template of the theme of a text box.
	/// </summary>
	[AvaloniaTest]
	public void Template_Comes_From_The_Theme_Of_A_Text_Box()
	{
		// Arrange
		SecretTextBox sut = new();

		Window window = new()
		{
			Content = sut
		};

		// Act
		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		sut.Template
			.Should()
			.NotBeNull();
	}

	/// <summary>
	/// <see cref="SecretTextBoxAutomationPeer.Value" />: a masked text gives an empty value, with the eye open or closed.
	/// </summary>
	[AvaloniaTest]
	public void Value_Of_A_Masked_Box_Is_Empty([Values] bool isRevealed)
	{
		// Arrange
		SecretTextBox box = new()
		{
			PasswordChar = '*',
			RevealPassword = isRevealed,
			Text = Text
		};

		IValueProvider sut = ControlAutomationPeer
			.CreatePeerForElement(box)
			.GetProvider<IValueProvider>()!;

		// Act
		string? value = sut.Value;

		// Assert
		value
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="SecretTextBoxAutomationPeer.Value" />: an open text is the value.
	/// </summary>
	[AvaloniaTest]
	public void Value_Of_An_Open_Box_Is_The_Text()
	{
		// Arrange
		SecretTextBox box = new()
		{
			Text = Text
		};

		IValueProvider sut = ControlAutomationPeer
			.CreatePeerForElement(box)
			.GetProvider<IValueProvider>()!;

		// Act
		string? value = sut.Value;

		// Assert
		value
			.Should()
			.Be(Text);
	}
	#endregion
}
