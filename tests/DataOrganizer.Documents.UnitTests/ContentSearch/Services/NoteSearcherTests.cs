using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Enums;
using DataOrganizer.Documents.ContentSearch.Services;
using DataOrganizer.Documents.Notes.Interfaces;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Factories;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Enums;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using NSubstitute;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Documents.UnitTests.ContentSearch.Services;

/// <summary>
/// Tests of <see cref="NoteSearcher" /> type.
/// </summary>
[TestFixture]
internal sealed class NoteSearcherTests
{
	#region Methods
	/// <summary>
	/// <see cref="NoteSearcher.CanSearch" />: the note of a folder, a file and a dataset is searched.
	/// </summary>
	[Test]
	public void CanSearch_Takes_Objects_Of_Every_Kind()
	{
		// Arrange
		ExplorerItemDtoBase[] objects =
		[
			ItemDtoFactory.CreateFolderDto(),
			ItemDtoFactory.CreateFileDto(),
			ItemDtoFactory.CreateFileDto(kind: EntityKind.Dataset)
		];

		using AutoMock mock = AutoMock.GetLoose();

		NoteSearcher sut = mock.Create<NoteSearcher>();

		// Act
		ExplorerItemDtoBase[] taken = [.. objects.Where(sut.CanSearch)];

		// Assert
		taken
			.Should()
			.Equal(objects);
	}

	/// <summary>
	/// <see cref="NoteSearcher.SearchAsync" />: an object without a note is searched and holds no match, an encrypted one too.
	/// </summary>
	[Test]
	public async Task SearchAsync_Counts_An_Object_Without_A_Note_As_Searched([Values] EncryptionStatus status, [Values] bool hasEmptyNote)
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto(encryptionStatus: status, note: hasEmptyNote ? [] : null);

		using AutoMock mock = AutoMock.GetLoose();

		NoteSearcher sut = mock.Create<NoteSearcher>();

		// Act
		ObjectSearchResult result = await sut.SearchAsync(
			folder,
			TextQueryFactory.CreateTextQuery(),
			limit: 10,
			CancellationToken.None);

		// Assert
		result.Status
			.Should()
			.Be(ObjectSearchStatus.Searched);

		result.Matches
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="NoteSearcher.SearchAsync" />: a note takes one match however many it holds, the first one with its place in the
	/// whole note.
	/// </summary>
	[Test]
	public async Task SearchAsync_Finds_The_First_Match_In_The_Note()
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto(note: [1]);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INoteCipher noteCipher = Substitute.For<INoteCipher>();

			noteCipher
				.Decode(folder)
				.Returns("line\nthe needle and a needle");

			builder.RegisterInstance(noteCipher);
		});

		NoteSearcher sut = mock.Create<NoteSearcher>();

		// Act
		ObjectSearchResult result = await sut.SearchAsync(
			folder,
			TextQueryFactory.CreateTextQuery(),
			limit: 10,
			CancellationToken.None);

		// Assert
		result.Status
			.Should()
			.Be(ObjectSearchStatus.Searched);

		result.Matches.Cast<ObjectNoteMatch>().Select(static x => x.Match.Offset)
			.Should()
			.Equal(9);
	}

	/// <summary>
	/// <see cref="NoteSearcher.SearchAsync" />: a note that does not open tells why: its object is encrypted, or the note cannot
	/// be read.
	/// </summary>
	[TestCase(EncryptionStatus.Encrypted, ObjectSearchStatus.Closed)]
	[TestCase(EncryptionStatus.Decrypted, ObjectSearchStatus.Unreadable)]
	public async Task SearchAsync_Tells_Why_A_Note_Does_Not_Open(EncryptionStatus status, ObjectSearchStatus expected)
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto(encryptionStatus: status, note: [1]);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INoteCipher noteCipher = Substitute.For<INoteCipher>();

			// The double would answer with an empty text.
			noteCipher
				.Decode(folder)
				.Returns((string?)null);

			builder.RegisterInstance(noteCipher);
		});

		NoteSearcher sut = mock.Create<NoteSearcher>();

		// Act
		ObjectSearchResult result = await sut.SearchAsync(
			folder,
			TextQueryFactory.CreateTextQuery(),
			limit: 10,
			CancellationToken.None);

		// Assert
		result.Status
			.Should()
			.Be(expected);

		result.Matches
			.Should()
			.BeEmpty();
	}
	#endregion
}
