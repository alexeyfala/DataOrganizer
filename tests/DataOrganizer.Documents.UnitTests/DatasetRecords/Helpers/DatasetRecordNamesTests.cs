using AwesomeAssertions;
using DataOrganizer.Documents.DatasetRecords.Helpers;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.Security.Helpers;
using DataOrganizer.TestSupport.Common;

namespace DataOrganizer.Documents.UnitTests.DatasetRecords.Helpers;

/// <summary>
/// Tests of <see cref="DatasetRecordNames" /> type.
/// </summary>
[TestFixture]
internal sealed class DatasetRecordNamesTests
{
	#region Methods
	/// <summary>
	/// <see cref="DatasetRecordNames.GetKey" />: a missing key differs from a record that has none by its kind.
	/// </summary>
	[Test]
	public void GetKey_Tells_The_Kinds_Of_Records_Apart()
	{
		// Act
		string? missingKey = DatasetRecordNames.GetKey(new KeyValueRecord());

		string? noKey = DatasetRecordNames.GetKey(new ValueRecord());

		// Assert
		missingKey
			.Should()
			.BeEmpty();

		noKey
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="DatasetRecordNames.GetShownName" />: a key-value record is named by its key, whether its value is hidden or
	/// not.
	/// </summary>
	[Test]
	public void GetShownName_Gives_The_Key_Of_A_Key_Value_Record([Values] bool isHidden)
	{
		// Arrange
		KeyValueRecord record = new()
		{
			IsHidden = isHidden,
			Key = RandomString.Create(10),
			Value = RandomString.Create(10)
		};

		// Act
		string? name = DatasetRecordNames.GetShownName(record);

		// Assert
		name
			.Should()
			.Be(record.Key);
	}

	/// <summary>
	/// <see cref="DatasetRecordNames.GetShownName" />: a group is named by its name.
	/// </summary>
	[Test]
	public void GetShownName_Gives_The_Name_Of_A_Group()
	{
		// Arrange
		RecordsGroup group = new()
		{
			Name = RandomString.Create(10)
		};

		// Act
		string? name = DatasetRecordNames.GetShownName(group);

		// Assert
		name
			.Should()
			.Be(group.Name);
	}

	/// <summary>
	/// <see cref="DatasetRecordNames.GetShownName" />: a value record is named by its value, or by the mask while the value
	/// is hidden.
	/// </summary>
	[Test]
	public void GetShownName_Gives_The_Shown_Value_Of_A_Value_Record([Values] bool isHidden)
	{
		// Arrange
		string value = RandomString.Create(10);

		string expected = isHidden
			? SecretMask.Apply(RandomString.Create(10), isHidden: true)!
			: value;

		ValueRecord record = new()
		{
			IsHidden = isHidden,
			Value = value
		};

		// Act
		string? name = DatasetRecordNames.GetShownName(record);

		// Assert
		name
			.Should()
			.Be(expected);
	}
	#endregion
}
