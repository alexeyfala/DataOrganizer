using AwesomeAssertions;
using DataOrganizer.Documents.Notes.Helpers;
using DataOrganizer.Infrastructure.DialogContracts.Helpers;
using DataOrganizer.TestSupport.Common;

namespace DataOrganizer.Documents.UnitTests.Notes.Helpers;

/// <summary>
/// Tests of <see cref="NoteHeaderBuilder" /> type.
/// </summary>
[TestFixture]
internal sealed class NoteHeaderBuilderTests
{
	#region Methods
	/// <summary>
	/// <see cref="NoteHeaderBuilder.Build" />: a name in quotes follows the label a blank name leaves alone, as in the
	/// header of a dialog that acts on an object.
	/// </summary>
	[Test]
	public void Build_Appends_The_Name_To_The_Label([Values(null, "", "   ")] string? blank)
	{
		// Arrange
		string name = RandomString.Create(10);

		// Act
		string label = NoteHeaderBuilder.Build(blank);

		string header = NoteHeaderBuilder.Build(name);

		// Assert
		header
			.Should()
			.Be(ObjectHeaderBuilder.Build(label, name));
	}
	#endregion
}
