using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using DataOrganizer.TestSupport.Guards.Dto;
using System.Linq;

namespace DataOrganizer.GuardTests.Guards.Markup;

/// <summary>
/// Guards the layout of the markup by the settings of XAML Styler, whether the extension is installed or not.
/// </summary>
[Guard]
[TestFixture]
internal sealed class XamlStylerLayoutTests
{
	#region Methods
	/// <summary>
	/// Every markup file is laid out as XAML Styler lays it out: indentation, attributes, closing brackets, elements
	/// without content and the ends of lines.
	/// </summary>
	[Test]
	public void Markup_Is_Laid_Out_As_XAML_Styler_Lays_It_Out()
	{
		// Arrange
		XamlStylerSettings settings = XamlStylerSettingsFile.Read();

		TextFile[] markup = [.. RepositoryFiles.EnumerateRepositoryFiles("*.axaml")];

		// Act
		string[] violations =
		[
			.. XamlStylerLayoutRules.FindUnsupportedSettings(settings),
			.. markup.SelectMany(file => XamlStylerLayoutRules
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
