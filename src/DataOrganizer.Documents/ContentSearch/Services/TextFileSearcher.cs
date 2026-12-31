using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Enums;
using DataOrganizer.Documents.ContentSearch.Helpers;
using DataOrganizer.Documents.ContentSearch.Interfaces;
using DataOrganizer.Documents.FileContents.Dto;
using DataOrganizer.Documents.FileContents.Enums;
using DataOrganizer.Documents.FileContents.Interfaces;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Hierarchy.Dto;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Documents.ContentSearch.Services;

/// <summary>
/// Searches the text of files.
/// </summary>
internal sealed class TextFileSearcher : IObjectSearcher
{
	#region Properties
	/// <inheritdoc />
	public ContentSearchScopes Scope => ContentSearchScopes.Files;
	#endregion

	#region Data
	/// <inheritdoc cref="IUnlockedFileTextReader" />
	private readonly IUnlockedFileTextReader _fileTextReader;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="TextFileSearcher" /> class.
	/// </summary>
	public TextFileSearcher(IUnlockedFileTextReader fileTextReader) => _fileTextReader = fileTextReader;
	#endregion

	#region Methods
	/// <inheritdoc />
	public bool CanSearch(ExplorerItemDtoBase item) => item is FileDto { Kind: EntityKind.File };

	/// <inheritdoc />
	public async Task<ObjectSearchResult> SearchAsync(
		ExplorerItemDtoBase item,
		TextQuery query,
		int limit,
		CancellationToken token)
	{
		FileTextReading reading = await _fileTextReader
			.ReadUnlockedAsync((FileDto)item)
			.ConfigureAwait(false);

		return new()
		{
			Item = item,
			Matches =
			[
				.. TextMatchFinder
					.Find(reading.Text, query)
					.TakeWhile(_ => !token.IsCancellationRequested)
					.Take(limit)
			],
			Status = reading.Status switch
			{
				FileTextStatus.Closed => ObjectSearchStatus.Closed,
				FileTextStatus.Damaged => ObjectSearchStatus.Unreadable,
				_ => ObjectSearchStatus.Searched
			}
		};
	}
	#endregion
}
