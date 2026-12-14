using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using AwesomeAssertions;
using DataOrganizer.UI.Behaviors.Input;

namespace DataOrganizer.UI.UnitTests.Behaviors.Input;

/// <summary>
/// Tests of <see cref="InputErrorBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class InputErrorBehaviorTests
{
	#region Methods
	/// <summary>
	/// <see cref="InputErrorBehavior.Error" />: no text takes the error off the control.
	/// </summary>
	[AvaloniaTest]
	public void Error_Null_Takes_The_Error_Off_The_Control()
	{
		// Arrange
		TextBox input = new();

		InputErrorBehavior sut = new()
		{
			Error = "Taken"
		};

		sut.Attach(input);

		// Act
		sut.Error = null;

		// Assert
		DataValidationErrors
			.GetHasErrors(input)
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="InputErrorBehavior.Error" />: a text set before the behavior is attached shows on the control once it is.
	/// </summary>
	[AvaloniaTest]
	public void Error_Set_Before_Attaching_Shows_Once_Attached()
	{
		// Arrange
		const string error = "Taken";

		TextBox input = new();

		InputErrorBehavior sut = new()
		{
			Error = error
		};

		// Act
		sut.Attach(input);

		// Assert
		object[] errors = [.. DataValidationErrors.GetErrors(input) ?? []];

		errors
			.Should()
			.Equal(error);
	}

	/// <summary>
	/// <see cref="InputErrorBehavior.Error" />: the text shows as the error of the control.
	/// </summary>
	[AvaloniaTest]
	public void Error_Shows_As_The_Error_Of_The_Control()
	{
		// Arrange
		const string error = "Taken";

		TextBox input = new();

		InputErrorBehavior sut = new();

		sut.Attach(input);

		// Act
		sut.Error = error;

		// Assert
		object[] errors = [.. DataValidationErrors.GetErrors(input) ?? []];

		errors
			.Should()
			.Equal(error);
	}
	#endregion
}
