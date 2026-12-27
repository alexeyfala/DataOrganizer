using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using DataOrganizer.TestSupport.Guards.Dto;
using System.Linq;

namespace DataOrganizer.GuardTests.Guards.Markup;

/// <summary>
/// Guards the attribute values and the comments of the markup by the settings of XAML Styler, whether the extension is
/// installed or not.
/// </summary>
[Guard]
[TestFixture]
internal sealed class XamlStylerValueTests
{
	#region Methods
	/// <summary>
	/// Every plain attribute value and every comment of every markup file is written as XAML Styler writes it.
	/// </summary>
	[Test]
	public void Values_And_Comments_Are_Written_As_XAML_Styler_Writes_Them()
	{
		// Arrange
		XamlStylerSettings settings = XamlStylerSettingsFile.Read();

		TextFile[] markup = [.. RepositoryFiles.EnumerateRepositoryFiles("*.axaml")];

		// Act
		string[] violations =
		[
			.. XamlStylerValueRules.FindUnsupportedSettings(settings),
			.. markup.SelectMany(file => XamlStylerValueRules
				.FindViolations(file.Text, settings)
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
