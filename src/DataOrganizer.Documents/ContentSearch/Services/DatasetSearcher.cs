using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Enums;
using DataOrganizer.Documents.ContentSearch.Helpers;
using DataOrganizer.Documents.ContentSearch.Interfaces;
using DataOrganizer.Documents.DatasetRecords.Helpers;
using DataOrganizer.Documents.FileContents.Dto;
using DataOrganizer.Documents.FileContents.Enums;
using DataOrganizer.Documents.FileContents.Interfaces;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Interfaces;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Documents.ContentSearch.Services;

/// <summary>
/// Searches the groups and the records of datasets.
/// </summary>
internal sealed class DatasetSearcher : IObjectSearcher
{
	#region Properties
	/// <inheritdoc />
	public ContentSearchScopes Scope => ContentSearchScopes.Datasets;
	#endregion

	#region Data
	/// <inheritdoc cref="IFileContentsReader" />
	private readonly IFileContentsReader _fileContentsReader;

	/// <inheritdoc cref="IJsonSerializer" />
	private readonly IJsonSerializer _jsonSerializer;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="DatasetSearcher" /> class.
	/// </summary>
	public DatasetSearcher(IFileContentsReader fileContentsReader, IJsonSerializer jsonSerializer)
	{
		_fileContentsReader = fileContentsReader;

		_jsonSerializer = jsonSerializer;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public bool CanSearch(ExplorerItemDtoBase item) => item is FileDto { Kind: EntityKind.Dataset };

	/// <inheritdoc />
	public async Task<ObjectSearchResult> SearchAsync(
		ExplorerItemDtoBase item,
		TextQuery query,
		int limit,
		CancellationToken token)
	{
		FileContentsReading reading = await _fileContentsReader
			.ReadUnlockedAsync((FileDto)item)
			.ConfigureAwait(false);

		return new()
		{
			Item = item,
			Matches = Find(
				reading.Contents,
				query,
				limit,
				token),
			Status = reading.Status switch
			{
				FileContentsStatus.Closed => ObjectSearchStatus.Closed,
				FileContentsStatus.Damaged => ObjectSearchStatus.Unreadable,
				_ => ObjectSearchStatus.Searched
			}
		};
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Finds the matches in the contents of a dataset and wipes the contents.
	/// </summary>
	private ContentMatchBase[] Find(
		byte[] contents,
		TextQuery query,
		int limit,
		CancellationToken token)
	{
		try
		{
			return
			[
				.. DatasetMatchFinder
					.Find(DatasetContents.Read(_jsonSerializer, contents), query)
					.TakeWhile(_ => !token.IsCancellationRequested)
					.Take(limit)
			];
		}
		finally
		{
			contents.ZeroMemory();
		}
	}
	#endregion
}
