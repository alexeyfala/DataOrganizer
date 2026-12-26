using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using DataOrganizer.UI.Behaviors.Input;
using DataOrganizer.UI.UnitTests.TestHelpers;
using System.Reactive;
using System.Reactive.Subjects;

namespace DataOrganizer.UI.UnitTests.Behaviors.Input;

/// <summary>
/// Tests of <see cref="FocusTextOnSignalBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class FocusTextOnSignalBehaviorTests
{
	#region Methods
	/// <summary>
	/// <see cref="FocusTextOnSignalBehavior.Signal" />: a box shown along with the signal takes the focus with its text
	/// selected.
	/// </summary>
	[AvaloniaTest]
	public void Signal_Focuses_The_Box_And_Selects_Its_Text()
	{
		// Arrange
		using Subject<Unit> signal = new();

		TextBox textBox = new()
		{
			IsVisible = false,
			Text = "query"
		};

		Interaction
			.GetBehaviors(textBox)
			.Add(new FocusTextOnSignalBehavior
			{
				Signal = signal
			});

		HeadlessWindow.Show(textBox);

		// Act
		textBox.IsVisible = true;

		signal.OnNext(Unit.Default);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		textBox.IsFocused
			.Should()
			.BeTrue();

		textBox.SelectedText
			.Should()
			.Be("query");
	}
	#endregion
}
