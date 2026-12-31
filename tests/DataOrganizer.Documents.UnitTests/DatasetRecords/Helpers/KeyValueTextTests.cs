using AwesomeAssertions;
using DataOrganizer.Documents.DatasetRecords.Helpers;

namespace DataOrganizer.Documents.UnitTests.DatasetRecords.Helpers;

/// <summary>
/// Tests of <see cref="KeyValueText" /> type.
/// </summary>
[TestFixture]
internal sealed class KeyValueTextTests
{
	#region Methods
	/// <summary>
	/// <see cref="KeyValueText.Compose" />: the key comes first, four spaces apart from the value.
	/// </summary>
	[Test]
	public void Compose_Puts_Four_Spaces_Between_The_Key_And_The_Value()
	{
		// Act
		string text = KeyValueText.Compose("key", "value");

		// Assert
		text
			.Should()
			.Be("key    value");
	}
	#endregion
}
