using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using DataOrganizer.UI.Behaviors.Security;
using DataOrganizer.UI.UnitTests.TestHelpers;

namespace DataOrganizer.UI.UnitTests.Behaviors.Security;

/// <summary>
/// Tests of <see cref="WipeReplacedTextBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class WipeReplacedTextBehaviorTests
{
	#region Methods
	/// <summary>
	/// <see cref="WipeReplacedTextBehavior" />: every value the input replaces is zeroed in place,
	/// so the typed prefixes leave no readable trace.
	/// </summary>
	[AvaloniaTest]
	public void Every_Replaced_Value_Is_Wiped()
	{
		// Arrange
		// new string(...) builds non-interned instances: wiping a literal would corrupt the intern pool.
		string first = new(['s']);

		string second = new(['s', 'e']);

		(_, TextBox input) = CreateSetup();

		// Act
		input.Text = first;

		input.Text = second;

		input.Text = null;

		// Assert
		first
			.Should()
			.Be(new string('\0', first.Length));

		second
			.Should()
			.Be(new string('\0', second.Length));
	}

	/// <summary>
	/// <see cref="WipeReplacedTextBehavior" />: the current value stays readable, only the replaced one is wiped.
	/// </summary>
	[AvaloniaTest]
	public void The_Current_Value_Is_Left_Alone()
	{
		// Arrange
		string typed = new(['s', 'e', 'c', 'r', 'e', 't']);

		(_, TextBox input) = CreateSetup();

		// Act
		input.Text = typed;

		// Assert
		input.Text
			.Should()
			.Be("secret");
	}

	/// <summary>
	/// <see cref="WipeReplacedTextBehavior" />: a detached behavior leaves later values alone.
	/// </summary>
	[AvaloniaTest]
	public void The_Detached_Behavior_Wipes_Nothing()
	{
		// Arrange
		string typed = new(['s', 'e', 'c', 'r', 'e', 't']);

		(WipeReplacedTextBehavior sut, TextBox input) = CreateSetup();

		input.Text = typed;

		// Act
		sut.Detach();

		input.Text = null;

		// Assert
		typed
			.Should()
			.Be("secret");
	}

	/// <summary>
	/// <see cref="WipeReplacedTextBehavior" />: a value replaced after the input has left the tree and come back is wiped.
	/// </summary>
	[AvaloniaTest]
	public void The_Replaced_Value_Is_Wiped_After_The_Input_Comes_Back()
	{
		// Arrange
		string typed = new(['s', 'e', 'c', 'r', 'e', 't']);

		Setup setup = CreateSetup();

		Window window = HeadlessWindow.Show(setup.Input);

		window.Content = null;

		Dispatcher
			.UIThread
			.RunJobs();

		window.Content = setup.Input;

		Dispatcher
			.UIThread
			.RunJobs();

		setup.Input.Text = typed;

		// Act
		setup.Input.Text = null;

		// Assert
		typed
			.Should()
			.Be(new string('\0', typed.Length));
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Builds the behavior attached to an input.
	/// </summary>
	private static Setup CreateSetup()
	{
		TextBox input = new();

		WipeReplacedTextBehavior sut = new();

		Interaction
			.GetBehaviors(input)
			.Add(sut);

		return new(sut, input);
	}
	#endregion

	#region Nested Types
	/// <summary>
	/// The behavior attached to an input.
	/// </summary>
	/// <param name="Sut">Behavior under test.</param>
	/// <param name="Input">Input the behavior is attached to.</param>
	private sealed record Setup(WipeReplacedTextBehavior Sut, TextBox Input);
	#endregion
}
