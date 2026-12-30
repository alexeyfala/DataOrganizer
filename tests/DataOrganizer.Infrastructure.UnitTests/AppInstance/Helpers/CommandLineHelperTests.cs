using AwesomeAssertions;
using DataOrganizer.Infrastructure.AppInstance.Constants;
using DataOrganizer.Infrastructure.AppInstance.Helpers;
using DataOrganizer.Shared.Common;

namespace DataOrganizer.Infrastructure.UnitTests.AppInstance.Helpers;

/// <summary>
/// Tests of <see cref="CommandLineHelper" /> type.
/// </summary>
[TestFixture]
internal sealed class CommandLineHelperTests
{
	#region Methods
	/// <summary>
	/// <see cref="CommandLineHelper.AddDebugArgs" />: a Debug build adds the console and the Debug level of the log to
	/// the arguments of the launch, a Release build adds nothing.
	/// </summary>
	[Test]
	public void AddDebugArgs_Adds_Arguments_Only_In_A_Debug_Build()
	{
		// Arrange
		string[] args = [CommandLineArguments.HelpArg];

		string[] expected = AppInfo.IsDebug
			? [.. args, CommandLineArguments.ConsoleArg, CommandLineArguments.DebugArg]
			: args;

		// Act
		string[] result = CommandLineHelper.AddDebugArgs(args);

		// Assert
		result
			.Should()
			.Equal(expected);
	}
	#endregion
}
