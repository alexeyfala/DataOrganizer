using AwesomeAssertions;
using DataOrganizer.Documents.DatasetRecords.Helpers;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.Shared.Services;

namespace DataOrganizer.Documents.UnitTests.DatasetRecords.Helpers;

/// <summary>
/// Tests of <see cref="DatasetContents" /> type.
/// </summary>
[TestFixture]
internal sealed class DatasetContentsTests
{
	#region Methods
	/// <summary>
	/// <see cref="DatasetContents.Read" />: a dataset never written, whose contents are no Json, holds no records.
	/// </summary>
	[Test]
	public void Read_Gives_No_Records_Of_A_Dataset_Never_Written()
	{
		// Act
		DatasetRecordBase[] records = DatasetContents.Read(new SystemTextJsonSerializer(), []);

		// Assert
		records
			.Should()
			.BeEmpty();
	}
	#endregion
}
