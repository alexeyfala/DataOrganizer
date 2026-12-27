using AwesomeAssertions;
using DataOrganizer.SystemIntegration.FileExecution.Dto;
using DataOrganizer.SystemIntegration.FileExecution.Services;
using DataOrganizer.TestSupport.Common;
using System.Threading.Tasks;

namespace DataOrganizer.SystemIntegration.UnitTests.FileExecution.Services;

/// <summary>
/// Tests of <see cref="SystemAppResolver" /> type.
/// </summary>
[TestFixture]
internal sealed class SystemAppResolverTests
{
	#region Methods
	/// <summary>
	/// <see cref="SystemAppResolver.ResolveAsync" />: the operating system chooses the program, and the opening goes on.
	/// </summary>
	[Test]
	public async Task ResolveAsync_Leaves_The_Program_To_The_System()
	{
		// Arrange
		SystemAppResolver sut = new();

		// Act
		AppResolution result = await sut.ResolveAsync(TestPath.Combine("Sandbox", "notes.txt"), isSensitive: false);

		// Assert
		result
			.Should()
			.Be(new SystemAppResolution());
	}
	#endregion
}
