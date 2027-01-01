using Avalonia.Platform.Storage;
using AwesomeAssertions;
using DataOrganizer.UI.Services;
using System;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Guards;

/// <summary>
/// Guards that the log forwarder still knows the entries of Avalonia about a link that did not open: under another area
/// their exception would bring the address into the log of the application.
/// </summary>
[TestFixture]
internal sealed class LauncherLogAreaContractTests
{
	#region Methods
	/// <summary>
	/// <see cref="AvaloniaLogForwarder.LauncherArea" />: Avalonia has the class that gives the area its name.
	/// </summary>
	[Test]
	public void LauncherArea_Names_A_Class_Of_Avalonia()
	{
		// Act
		Type[] types = typeof(ILauncher)
			.Assembly
			.GetTypes();

		// Assert
		types.Where(static x => x.Name == AvaloniaLogForwarder.LauncherArea)
			.Should()
			.ContainSingle();
	}
	#endregion
}
