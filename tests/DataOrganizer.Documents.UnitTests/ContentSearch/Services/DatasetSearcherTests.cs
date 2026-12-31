using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Enums;
using DataOrganizer.Documents.ContentSearch.Services;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.Documents.FileContents.Dto;
using DataOrganizer.Documents.FileContents.Enums;
using DataOrganizer.Documents.FileContents.Interfaces;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Factories;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.Shared.Interfaces;
using DataOrganizer.Shared.Services;
using NSubstitute;
using System;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Documents.UnitTests.ContentSearch.Services;

/// <summary>
/// Tests of <see cref="DatasetSearcher" /> type.
/// </summary>
[TestFixture]
internal sealed class DatasetSearcherTests
{
	#region Methods
	/// <summary>
	/// <see cref="DatasetSearcher.CanSearch" />: only datasets are read, not text files.
	/// </summary>
	[TestCase(EntityKind.Dataset, true)]
	[TestCase(EntityKind.File, false)]
	public void CanSearch_Takes_Only_Datasets(EntityKind kind, bool expected)
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto(kind: kind);

		using AutoMock mock = AutoMock.GetLoose();

		DatasetSearcher sut = mock.Create<DatasetSearcher>();

		// Act
		bool canSearch = sut.CanSearch(file);

		// Assert
		canSearch
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="DatasetSearcher.SearchAsync" />: no more matches come than the limit allows.
	/// </summary>
	[Test]
	public async Task SearchAsync_Ends_At_The_Limit()
	{
		// Arrange
		FileDto dataset = ItemDtoFactory.CreateFileDto(kind: EntityKind.Dataset);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsReader contentsReader = Substitute.For<IFileContentsReader>();

			contentsReader
				.ReadUnlockedAsync(dataset)
				.Returns(new FileContentsReading
				{
					Contents = CreateContents(recordCount: 3),
					Status = FileContentsStatus.Opened
				});

			builder.RegisterInstance(contentsReader);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		DatasetSearcher sut = mock.Create<DatasetSearcher>();

		// Act
		ObjectSearchResult result = await sut.SearchAsync(
			dataset,
			TextQueryFactory.CreateTextQuery(),
			2,
			CancellationToken.None);

		// Assert
		result.Matches
			.Should()
			.HaveCount(2);
	}

	/// <summary>
	/// <see cref="DatasetSearcher.SearchAsync" />: a search cancelled while the dataset is read does not go through its
	/// records.
	/// </summary>
	[Test]
	public async Task SearchAsync_Ends_Inside_A_Dataset_Once_Cancelled()
	{
		// Arrange
		FileDto dataset = ItemDtoFactory.CreateFileDto(kind: EntityKind.Dataset);

		using CancellationTokenSource cancellation = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsReader contentsReader = Substitute.For<IFileContentsReader>();

			contentsReader
				.ReadUnlockedAsync(dataset)
				.Returns(_ =>
				{
					cancellation.Cancel();

					return new FileContentsReading
					{
						Contents = CreateContents(recordCount: 3),
						Status = FileContentsStatus.Opened
					};
				});

			builder.RegisterInstance(contentsReader);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		DatasetSearcher sut = mock.Create<DatasetSearcher>();

		// Act
		ObjectSearchResult result = await sut.SearchAsync(
			dataset,
			TextQueryFactory.CreateTextQuery(),
			10,
			cancellation.Token);

		// Assert
		result.Matches
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="DatasetSearcher.SearchAsync" />: a dataset never written counts as searched, a closed and a damaged one do
	/// not.
	/// </summary>
	[TestCase(FileContentsStatus.Opened, ObjectSearchStatus.Searched)]
	[TestCase(FileContentsStatus.Closed, ObjectSearchStatus.Closed)]
	[TestCase(FileContentsStatus.Damaged, ObjectSearchStatus.Unreadable)]
	public async Task SearchAsync_Tells_What_Came_Of_The_Dataset(FileContentsStatus status, ObjectSearchStatus expected)
	{
		// Arrange
		FileDto dataset = ItemDtoFactory.CreateFileDto(kind: EntityKind.Dataset);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsReader contentsReader = Substitute.For<IFileContentsReader>();

			contentsReader
				.ReadUnlockedAsync(dataset)
				.Returns(new FileContentsReading { Status = status });

			builder.RegisterInstance(contentsReader);
		});

		DatasetSearcher sut = mock.Create<DatasetSearcher>();

		// Act
		ObjectSearchResult result = await sut.SearchAsync(
			dataset,
			TextQueryFactory.CreateTextQuery(),
			10,
			CancellationToken.None);

		// Assert
		result.Status
			.Should()
			.Be(expected);

		result.Item
			.Should()
			.BeSameAs(dataset);
	}

	/// <summary>
	/// <see cref="DatasetSearcher.SearchAsync" />: the contents read are wiped, those that turn out to be no records too.
	/// </summary>
	[Test]
	public async Task SearchAsync_Wipes_The_Contents([Values] bool isDamaged)
	{
		// Arrange
		FileDto dataset = ItemDtoFactory.CreateFileDto(kind: EntityKind.Dataset);

		byte[] contents = CreateContents(recordCount: 3);

		if (isDamaged)
		{
			contents = contents[..(contents.Length / 2)];
		}

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsReader contentsReader = Substitute.For<IFileContentsReader>();

			contentsReader
				.ReadUnlockedAsync(dataset)
				.Returns(new FileContentsReading
				{
					Contents = contents,
					Status = FileContentsStatus.Opened
				});

			builder.RegisterInstance(contentsReader);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		DatasetSearcher sut = mock.Create<DatasetSearcher>();

		// Act
		Func<Task> act = () => sut.SearchAsync(
			dataset,
			TextQueryFactory.CreateTextQuery(),
			10,
			CancellationToken.None);

		// Assert
		if (isDamaged)
		{
			await act
				.Should()
				.ThrowAsync<JsonException>();
		}
		else
		{
			await act();
		}

		contents
			.Should()
			.OnlyContain(static x => x == 0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Creates the stored contents of a dataset whose records all hold the word "needle".
	/// </summary>
	private static byte[] CreateContents(int recordCount)
	{
		DatasetRecordBase[] records = [.. Enumerable.Range(1, recordCount).Select(static x => new ValueRecord { Value = $"needle {x}" })];

		return new SystemTextJsonSerializer().SerializeToUtf8Bytes(records);
	}
	#endregion
}
