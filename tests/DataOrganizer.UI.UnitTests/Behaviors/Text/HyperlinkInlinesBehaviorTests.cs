using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using DataOrganizer.UI.Behaviors.Text;
using DataOrganizer.UI.UnitTests.TestHelpers;
using System;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Behaviors.Text;

/// <summary>
/// Tests of <see cref="HyperlinkInlinesBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class HyperlinkInlinesBehaviorTests
{
	#region Methods
	/// <summary>
	/// <see cref="HyperlinkInlinesBehavior.Text" />: the URL of a new text becomes a link after the block has left the tree
	/// and come back.
	/// </summary>
	[AvaloniaTest]
	public void Text_Turns_A_Url_Into_A_Link_After_The_Block_Comes_Back()
	{
		// Arrange
		TextBlock textBlock = new();

		HyperlinkInlinesBehavior sut = new();

		Interaction
			.GetBehaviors(textBlock)
			.Add(sut);

		Window window = HeadlessWindow.Show(textBlock);

		window.Content = null;

		Dispatcher
			.UIThread
			.RunJobs();

		window.Content = textBlock;

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		sut.Text = "See https://example.com/a.";

		// Assert
		textBlock.Inlines!.OfType<InlineUIContainer>().Select(static x => ((HyperlinkButton)x.Child).NavigateUri)
			.Should()
			.Equal(new Uri("https://example.com/a"));
	}
	#endregion
}
