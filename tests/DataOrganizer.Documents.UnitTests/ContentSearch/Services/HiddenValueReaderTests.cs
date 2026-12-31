using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Services;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.Documents.FileContents.Interfaces;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Enums;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.Shared.Interfaces;
using DataOrganizer.Shared.Services;
using NSubstitute;
using System;
using System.Threading.Tasks;

namespace DataOrganizer.Documents.UnitTests.ContentSearch.Services;

/// <summary>
/// Tests of <see cref="HiddenValueReader" /> type.
/// </summary>
[TestFixture]
internal sealed class HiddenValueReaderTests
{
	#region Methods
	/// <summary>
	/// <see cref="HiddenValueReader.ReadAsync" />: nothing is read from a dataset edited after the search, whose places may
	/// hold other values, nor from an encrypted one.
	/// </summary>
	[TestCase(true, EncryptionStatus.None)]
	[TestCase(false, EncryptionStatus.Encrypted)]
	public async Task ReadAsync_Leaves_A_Changed_And_An_Encrypted_Dataset_Alone(bool isChanged, EncryptionStatus status)
	{
		// Arrange
		FileDto dataset = ItemDtoFactory.CreateFileDto(encryptionStatus: status, kind: EntityKind.Dataset);

		IFileContentsOpener contentsOpener = Substitute.For<IFileContentsOpener>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(contentsOpener));

		HiddenValueReader sut = mock.Create<HiddenValueReader>();

		// Act
		string? value = await sut.ReadAsync(CreateRequest(dataset, isChanged: isChanged));

		// Assert
		value
			.Should()
			.BeNull();

		await contentsOpener.DidNotReceive().OpenAsync(
			Arg.Any<Guid>(),
			Arg.Any<Guid?>(),
			Arg.Any<string?>(),
			Arg.Any<EntityKind>());
	}

	/// <summary>
	/// <see cref="HiddenValueReader.ReadAsync" />: the contents of a decrypted dataset are opened by the key of its keeper.
	/// </summary>
	[Test]
	public async Task ReadAsync_Opens_A_Decrypted_Dataset_By_The_Key_Of_Its_Keeper()
	{
		// Arrange
		FileDto dataset = ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Decrypted, kind: EntityKind.Dataset);

		FolderDto keeper = ItemDtoFactory.CreateKeeperDto(isUnlocked: true);

		dataset.Parent = keeper;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsOpener contentsOpener = Substitute.For<IFileContentsOpener>();

			contentsOpener
				.OpenAsync(dataset.Id, keeper.Id, dataset.Name, EntityKind.Dataset)
				.Returns(CreateContents());

			builder.RegisterInstance(contentsOpener);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		HiddenValueReader sut = mock.Create<HiddenValueReader>();

		// Act
		string? value = await sut.ReadAsync(CreateRequest(dataset));

		// Assert
		value
			.Should()
			.Be("first");
	}

	/// <summary>
	/// <see cref="HiddenValueReader.ReadAsync" />: contents that cannot be parsed give no value.
	/// </summary>
	[Test]
	public async Task ReadAsync_Returns_Null_For_Broken_Contents()
	{
		// Arrange
		FileDto dataset = ItemDtoFactory.CreateFileDto(kind: EntityKind.Dataset);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsOpener contentsOpener = Substitute.For<IFileContentsOpener>();

			contentsOpener
				.OpenAsync(dataset.Id, null, dataset.Name, EntityKind.Dataset)
				.Returns("[{"u8.ToArray());

			builder.RegisterInstance(contentsOpener);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		HiddenValueReader sut = mock.Create<HiddenValueReader>();

		// Act
		string? value = await sut.ReadAsync(CreateRequest(dataset));

		// Assert
		value
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="HiddenValueReader.ReadAsync" />: the value comes from the place where the search has found it, in a group
	/// too; a place that holds another kind of a record, another key or nothing gives no value.
	/// </summary>
	[TestCase(0, "key", "first")]
	[TestCase(2, null, "second")]
	[TestCase(3, "key", "third")]
	[TestCase(0, "other", null)]
	[TestCase(0, null, null)]
	[TestCase(1, null, null)]
	[TestCase(2, "key", null)]
	[TestCase(4, null, null)]
	public async Task ReadAsync_Takes_The_Value_From_Its_Place(
		int position,
		string? key,
		string? expected)
	{
		// Arrange
		FileDto dataset = ItemDtoFactory.CreateFileDto(kind: EntityKind.Dataset);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsOpener contentsOpener = Substitute.For<IFileContentsOpener>();

			contentsOpener
				.OpenAsync(dataset.Id, null, dataset.Name, EntityKind.Dataset)
				.Returns(CreateContents());

			builder.RegisterInstance(contentsOpener);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		HiddenValueReader sut = mock.Create<HiddenValueReader>();

		// Act
		string? value = await sut.ReadAsync(CreateRequest(dataset, key, position));

		// Assert
		value
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="HiddenValueReader.ReadAsync" />: the opened contents are wiped, those that cannot be parsed too.
	/// </summary>
	[Test]
	public async Task ReadAsync_Wipes_The_Contents([Values] bool isBroken)
	{
		// Arrange
		FileDto dataset = ItemDtoFactory.CreateFileDto(kind: EntityKind.Dataset);

		byte[] contents = isBroken ? "[{"u8.ToArray() : CreateContents();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsOpener contentsOpener = Substitute.For<IFileContentsOpener>();

			contentsOpener
				.OpenAsync(dataset.Id, null, dataset.Name, EntityKind.Dataset)
				.Returns(contents);

			builder.RegisterInstance(contentsOpener);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		HiddenValueReader sut = mock.Create<HiddenValueReader>();

		// Act
		_ = await sut.ReadAsync(CreateRequest(dataset));

		// Assert
		contents
			.Should()
			.OnlyContain(static x => x == 0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Creates the contents of a dataset: a record with a key, a group of a value alone and one more record with the same key.
	/// </summary>
	private static byte[] CreateContents()
	{
		DatasetRecordBase[] records =
		[
			new KeyValueRecord
			{
				IsHidden = true,
				Key = "key",
				Value = "first"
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
	/// Creates a request for the first record of the dataset or for another place.
	/// </summary>
	private static HiddenValueRequest CreateRequest(
		FileDto dataset,
		string? key = "key",
		int position = 0,
		bool isChanged = false)
	{
		return new()
		{
			File = dataset,
			IsChanged = isChanged,
			Key = key,
			Position = position
		};
	}
	#endregion
}
