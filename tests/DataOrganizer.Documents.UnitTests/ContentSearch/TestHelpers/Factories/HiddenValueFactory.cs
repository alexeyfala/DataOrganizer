using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.Shared.Services;

namespace DataOrganizer.Documents.UnitTests.ContentSearch.TestHelpers.Factories;

/// <summary>
/// Creates the data of the hidden values that the content search has found.
/// </summary>
internal static class HiddenValueFactory
{
	#region Methods
	/// <summary>
	/// Creates the contents of a dataset: a record with a key, a group of a value alone and one more record with the same key.
	/// </summary>
	public static byte[] CreateContents(string firstValue = "first")
	{
		DatasetRecordBase[] records =
		[
			new KeyValueRecord
			{
				IsHidden = true,
				Key = "key",
				Value = firstValue
			},
			new RecordsGroup
			{
				Children =
				{
					new ValueRecord
					{
						IsHidden = true,
						Value = "second"
					}
				},
				Name = "group"
			},
			// Shown in the stored dataset: the read-only mode of the editor hides a value without saving it.
			new KeyValueRecord
			{
				Key = "key",
				Value = "third"
			}
		];

		return new SystemTextJsonSerializer().SerializeToUtf8Bytes(records);
	}

	/// <summary>
	/// Creates a request for the first record of a dataset or for another place.
	/// </summary>
	public static HiddenValueRequest CreateHiddenValueRequest(
		FileDto? dataset = null,
		string? key = "key",
		int position = 0,
		bool isChanged = false)
	{
		return new()
		{
			File = dataset ?? ItemDtoFactory.CreateFileDto(kind: EntityKind.Dataset),
			IsChanged = isChanged,
			Key = key,
			Position = position
		};
	}
	#endregion
}
