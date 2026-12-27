using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using DataOrganizer.TestSupport.Guards.Dto;
using System.Linq;

namespace DataOrganizer.GuardTests.Guards.Markup;

/// <summary>
/// Guards that the bindings of the markup state their modes, which show the intent of the code: without one, the
/// property of the target decides whether the binding writes its source.
/// </summary>
[Guard]
[TestFixture]
internal sealed class BindingModeTests
{
	#region Methods
	/// <summary>
	/// Every binding to data states its mode; a command, its parameter, a reference to an object, a multi-binding and a
	/// template binding that is not two-way state none.
	/// </summary>
	[Test]
	public void Only_Bindings_To_Data_State_Their_Mode()
	{
		// Arrange
		TextFile[] markup = [.. RepositoryFiles.EnumerateRepositoryFiles("*.axaml")];

		// Act
		string[] violations =
		[
			.. markup.SelectMany(static file => BindingModeRules
				.FindViolations(file.Text)
				.Select(x => x.Describe(file.FilePath)))
		];

		// Assert
		markup
			.Should()
			.NotBeEmpty();

		violations
			.Should()
			.HaveCount(0);
	}
	#endregion
}
