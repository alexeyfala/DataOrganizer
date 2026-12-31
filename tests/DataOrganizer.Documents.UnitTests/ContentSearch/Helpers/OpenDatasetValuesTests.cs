using AwesomeAssertions;
using DataOrganizer.Documents.ContentSearch.Helpers;
using DataOrganizer.Documents.DatasetRecords.Models;

namespace DataOrganizer.Documents.UnitTests.ContentSearch.Helpers;

/// <summary>
/// Tests of <see cref="OpenDatasetValues" /> type.
/// </summary>
[TestFixture]
internal sealed class OpenDatasetValuesTests
{
	#region Methods
	/// <summary>
	/// <see cref="OpenDatasetValues.Shows" />: only the same open value under the same key at the same place is shown.
	/// </summary>
	[TestCase(1, "key", "value", true)]
	[TestCase(1, "key", "edited", false)]
	[TestCase(1, "edited", "value", false)]
	[TestCase(1, null, "value", false)]
	[TestCase(0, "key", "value", false)]
	[TestCase(2, "key", "value", false)]
	[TestCase(3, null, "value", true)]
	[TestCase(4, null, "value", false)]
	public void Shows_Only_The_Same_Open_Value(
		int position,
		string? key,
		string value,
		bool expected)
	{
		// Arrange
		RecordsGroup group = new()
		{
			Children =
			[
				new KeyValueRecord
				{
					Key = "key",
					Value = "value"
				},
				new KeyValueRecord
				{
					IsHidden = true,
					Key = "key",
					Value = "value"
				}
			]
		};

		OpenDatasetValues sut = new([group, new ValueRecord { Value = "value" }]);

		// Act
		bool isShown = sut.Shows(position, key, value);

		// Assert
		isShown
			.Should()
			.Be(expected);
	}
	#endregion
}
