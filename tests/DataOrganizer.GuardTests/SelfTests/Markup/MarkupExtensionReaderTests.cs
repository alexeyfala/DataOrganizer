using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using System.Linq;
using System.Xml.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Markup;

/// <summary>
/// Tests of <see cref="MarkupExtensionReader" /> type.
/// </summary>
[TestFixture]
internal sealed class MarkupExtensionReaderTests
{
	#region Methods
	/// <summary>
	/// <see cref="MarkupExtensionReader.EnumerateExtensions" />: the markup extensions of every attribute are found, each
	/// before the ones nested in its arguments; a plain value and a nested element give none.
	/// </summary>
	[Test]
	public void EnumerateExtensions_Finds_The_Extensions_Of_The_Attributes()
	{
		// Arrange
		XElement element = XElement.Parse("<A P=\"{X {Y}, M={Z}}\" Q=\"text\" R=\"{V}\"><B S=\"{W}\" /></A>");

		// Act
		string[] found = [.. MarkupExtensionReader.EnumerateExtensions(element).Select(static x => x.TypeName)];

		// Assert
		found
			.Should()
			.Equal(
				"X",
				"Y",
				"Z",
				"V");
	}
	#endregion
}
