using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Documents.ContentSearch.Interfaces;
using DataOrganizer.Documents.ContentSearch.Services;
using DataOrganizer.Documents.FileContents.Interfaces;
using DataOrganizer.Documents.UnitTests.ContentSearch.TestHelpers.Factories;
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
	/// <see cref="HiddenValueReader.PrepareAsync" />: nothing is read from a dataset edited after the search, whose places may
	/// hold other values, nor from an encrypted one.
	/// </summary>
	[TestCase(true, EncryptionStatus.None)]
	[TestCase(false, EncryptionStatus.Encrypted)]
	public async Task PrepareAsync_Leaves_A_Changed_And_An_Encrypted_Dataset_Alone(bool isChanged, EncryptionStatus status)
	{
		// Arrange
		FileDto dataset = ItemDtoFactory.CreateFileDto(encryptionStatus: status, kind: EntityKind.Dataset);

		IFileContentsOpener contentsOpener = Substitute.For<IFileContentsOpener>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(contentsOpener));

		HiddenValueReader sut = mock.Create<HiddenValueReader>();

		// Act
		using IStoredHiddenValue? value = await sut.PrepareAsync(HiddenValueFactory.CreateHiddenValueRequest(dataset, isChanged: isChanged));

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
	/// <see cref="HiddenValueReader.PrepareAsync" />: the contents of a decrypted dataset are read as they are stored, and
	/// nothing opens them before the value is asked for.
	/// </summary>
	[Test]
	public async Task PrepareAsync_Opens_Nothing_Before_The_Value_Is_Asked_For()
	{
		// Arrange
		FileDto dataset = ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Decrypted, kind: EntityKind.Dataset);

		dataset.Parent = ItemDtoFactory.CreateKeeperDto(isUnlocked: true);

		byte[] stored = [1, 2, 3];

		IUnlockedContentsOpener unlockedContentsOpener = Substitute.For<IUnlockedContentsOpener>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsOpener contentsOpener = Substitute.For<IFileContentsOpener>();

			contentsOpener
				.OpenAsync(dataset.Id, null, dataset.Name, EntityKind.Dataset)
				.Returns(stored);

			unlockedContentsOpener
				.OpenUnlocked(dataset, stored)
				.Returns(HiddenValueFactory.CreateContents());

			builder.RegisterInstance(contentsOpener);

			builder.RegisterInstance(unlockedContentsOpener);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		HiddenValueReader sut = mock.Create<HiddenValueReader>();

		// Act
		using IStoredHiddenValue? value = await sut.PrepareAsync(HiddenValueFactory.CreateHiddenValueRequest(dataset));

		// Assert
		unlockedContentsOpener
			.DidNotReceive()
			.OpenUnlocked(Arg.Any<FileDto>(), Arg.Any<byte[]>());

		value!.Open()
			.Should()
			.Be("first");
	}

	/// <summary>
	/// <see cref="HiddenValueReader.PrepareAsync" />: a dataset that cannot be read gives no value.
	/// </summary>
	[Test]
	public async Task PrepareAsync_Returns_Null_For_An_Unread_Dataset()
	{
		// Arrange
		FileDto dataset = ItemDtoFactory.CreateFileDto(kind: EntityKind.Dataset);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsOpener contentsOpener = Substitute.For<IFileContentsOpener>();

			// The double would answer with empty contents.
			contentsOpener
				.OpenAsync(dataset.Id, null, dataset.Name, EntityKind.Dataset)
				.Returns((byte[]?)null);

			builder.RegisterInstance(contentsOpener);
		});

		HiddenValueReader sut = mock.Create<HiddenValueReader>();

		// Act
		using IStoredHiddenValue? value = await sut.PrepareAsync(HiddenValueFactory.CreateHiddenValueRequest(dataset));

		// Assert
		value
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="HiddenValueReader.ReadAsync" />: the value is opened at once, and the stored contents are wiped.
	/// </summary>
	[Test]
	public async Task ReadAsync_Opens_The_Value_And_Wipes_The_Stored_Contents()
	{
		// Arrange
		FileDto dataset = ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Decrypted, kind: EntityKind.Dataset);

		byte[] stored = [1, 2, 3];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsOpener contentsOpener = Substitute.For<IFileContentsOpener>();

			contentsOpener
				.OpenAsync(dataset.Id, null, dataset.Name, EntityKind.Dataset)
				.Returns(stored);

			IUnlockedContentsOpener unlockedContentsOpener = Substitute.For<IUnlockedContentsOpener>();

			unlockedContentsOpener
				.OpenUnlocked(dataset, stored)
				.Returns(HiddenValueFactory.CreateContents());

			builder.RegisterInstance(contentsOpener);

			builder.RegisterInstance(unlockedContentsOpener);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		HiddenValueReader sut = mock.Create<HiddenValueReader>();

		// Act
		string? value = await sut.ReadAsync(HiddenValueFactory.CreateHiddenValueRequest(dataset));

		// Assert
		value
			.Should()
			.Be("first");

		stored
			.Should()
			.OnlyContain(static x => x == 0);
	}
	#endregion
}
