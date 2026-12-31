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
/// Tests of <see cref="FocusOnSignalBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class FocusOnSignalBehaviorTests
{
	#region Methods
	/// <summary>
	/// <see cref="FocusOnSignalBehaviorBase.Signal" />: a control out of sight takes the focus only once it is shown.
	/// </summary>
	[AvaloniaTest]
	public void Signal_Gives_The_Focus_To_A_Control_Out_Of_Sight_Once_It_Is_Shown()
	{
		// Arrange
		using Subject<Unit> signal = new();

		ScrollViewer sut = new()
		{
			Focusable = true
		};

		Interaction
			.GetBehaviors(sut)
			.Add(new FocusOnSignalBehavior
			{
				Signal = signal
			});

		TextBox outside = new();

		DockPanel panel = new()
		{
			Children =
			{
				outside,
				sut
			}
		};

		HeadlessWindow.Show(panel);

		panel.Children.Remove(sut);

		outside.Focus();

		signal.OnNext(Unit.Default);

		Dispatcher
			.UIThread
			.RunJobs();

		bool isFocusLeftOutside = outside.IsFocused;

		// Act
		panel.Children.Add(sut);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		isFocusLeftOutside
			.Should()
			.BeTrue();

		sut.IsFocused
			.Should()
			.BeTrue();
	}
	#endregion
}
