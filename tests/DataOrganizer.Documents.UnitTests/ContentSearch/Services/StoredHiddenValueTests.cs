using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Documents.ContentSearch.Services;
using DataOrganizer.Documents.FileContents.Interfaces;
using DataOrganizer.Documents.UnitTests.ContentSearch.TestHelpers.Factories;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Enums;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.Shared.Interfaces;
using DataOrganizer.Shared.Services;
using NSubstitute;

namespace DataOrganizer.Documents.UnitTests.ContentSearch.Services;

/// <summary>
/// Tests of <see cref="StoredHiddenValue" /> type.
/// </summary>
[TestFixture]
internal sealed class StoredHiddenValueTests
{
	#region Methods
	/// <summary>
	/// <see cref="StoredHiddenValue.Dispose" />: the value, open or not, is given out no more, and the stored contents are
	/// wiped.
	/// </summary>
	[Test]
	public void Dispose_Forgets_The_Value([Values] bool isOpened)
	{
		// Arrange
		byte[] stored = HiddenValueFactory.CreateContents();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IUnlockedContentsOpener contentsOpener = Substitute.For<IUnlockedContentsOpener>();

			contentsOpener
				.OpenUnlocked(Arg.Any<FileDto>(), stored)
				.Returns(_ => HiddenValueFactory.CreateContents());

			builder.RegisterInstance(contentsOpener);

			builder.RegisterInstance(HiddenValueFactory.CreateHiddenValueRequest());

			builder.RegisterInstance(stored);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		StoredHiddenValue sut = mock.Create<StoredHiddenValue>();

		if (isOpened)
		{
			_ = sut.Open();
		}

		// Act
		sut.Dispose();

		// Assert
		sut.Open()
			.Should()
			.BeNull();

		stored
			.Should()
			.OnlyContain(static x => x == 0);
	}

	/// <summary>
	/// <see cref="StoredHiddenValue.Open" />: once the contents of the dataset are hidden, the value is given out no more, an
	/// opened one too, even after they are shown again, and the stored contents are wiped.
	/// </summary>
	[Test]
	public void Open_Gives_Nothing_Once_The_Contents_Are_Hidden([Values] bool isOpened)
	{
		// Arrange
		FileDto dataset = ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Decrypted, kind: EntityKind.Dataset);

		byte[] stored = HiddenValueFactory.CreateContents();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IUnlockedContentsOpener contentsOpener = Substitute.For<IUnlockedContentsOpener>();

			contentsOpener
				.OpenUnlocked(dataset, stored)
				.Returns(_ => HiddenValueFactory.CreateContents());

			builder.RegisterInstance(contentsOpener);

			builder.RegisterInstance(HiddenValueFactory.CreateHiddenValueRequest(dataset));

			builder.RegisterInstance(stored);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		StoredHiddenValue sut = mock.Create<StoredHiddenValue>();

		string? before = isOpened ? sut.Open() : null;

		dataset.EncryptionStatus = EncryptionStatus.Encrypted;

		// Act
		string? value = sut.Open();

		dataset.EncryptionStatus = EncryptionStatus.Decrypted;

		string? valueShownAgain = sut.Open();

		// Assert
		before
			.Should()
			.Be(isOpened ? "first" : null);

		value
			.Should()
			.BeNull();

		valueShownAgain
			.Should()
			.BeNull();

		stored
			.Should()
			.OnlyContain(static x => x == 0);
	}

	/// <summary>
	/// <see cref="StoredHiddenValue.Open" />: the contents are opened once, however often the value is asked for, a refused one
	/// too.
	/// </summary>
	[TestCase("key", "first")]
	[TestCase("other", null)]
	public void Open_Opens_The_Contents_Once(string key, string? expected)
	{
		// Arrange
		IUnlockedContentsOpener contentsOpener = Substitute.For<IUnlockedContentsOpener>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			contentsOpener
				.OpenUnlocked(Arg.Any<FileDto>(), Arg.Any<byte[]>())
				.Returns(_ => HiddenValueFactory.CreateContents());

			builder.RegisterInstance(contentsOpener);

			builder.RegisterInstance(HiddenValueFactory.CreateHiddenValueRequest(key: key));

			builder.RegisterInstance(new byte[10]);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		StoredHiddenValue sut = mock.Create<StoredHiddenValue>();

		// Act
		string?[] values = [sut.Open(), sut.Open()];

		// Assert
		values
			.Should()
			.Equal(expected, expected);

		contentsOpener
			.Received(1)
			.OpenUnlocked(Arg.Any<FileDto>(), Arg.Any<byte[]>());
	}

	/// <summary>
	/// <see cref="StoredHiddenValue.Open" />: an empty value, which has nothing to hide, is refused.
	/// </summary>
	[Test]
	public void Open_Returns_Null_For_An_Empty_Value()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IUnlockedContentsOpener contentsOpener = Substitute.For<IUnlockedContentsOpener>();

			contentsOpener
				.OpenUnlocked(Arg.Any<FileDto>(), Arg.Any<byte[]>())
				.Returns(HiddenValueFactory.CreateContents(firstValue: string.Empty));

			builder.RegisterInstance(contentsOpener);

			builder.RegisterInstance(HiddenValueFactory.CreateHiddenValueRequest());

			builder.RegisterInstance(new byte[10]);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		StoredHiddenValue sut = mock.Create<StoredHiddenValue>();

		// Act
		string? value = sut.Open();

		// Assert
		value
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="StoredHiddenValue.Open" />: contents that cannot be parsed give no value.
	/// </summary>
	[Test]
	public void Open_Returns_Null_For_Broken_Contents()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IUnlockedContentsOpener contentsOpener = Substitute.For<IUnlockedContentsOpener>();

			contentsOpener
				.OpenUnlocked(Arg.Any<FileDto>(), Arg.Any<byte[]>())
				.Returns("[{"u8.ToArray());

			builder.RegisterInstance(contentsOpener);

			builder.RegisterInstance(HiddenValueFactory.CreateHiddenValueRequest());

			builder.RegisterInstance(new byte[10]);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		StoredHiddenValue sut = mock.Create<StoredHiddenValue>();

		// Act
		string? value = sut.Open();

		// Assert
		value
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="StoredHiddenValue.Open" />: the value comes from the place where the search has found it, in a group too; a
	/// place that holds another kind of a record, another key or nothing gives no value.
	/// </summary>
	[TestCase(0, "key", "first")]
	[TestCase(2, null, "second")]
	[TestCase(3, "key", "third")]
	[TestCase(0, "other", null)]
	[TestCase(0, null, null)]
	[TestCase(1, null, null)]
	[TestCase(2, "key", null)]
	[TestCase(4, null, null)]
	public void Open_Takes_The_Value_From_Its_Place(
		int position,
		string? key,
		string? expected)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IUnlockedContentsOpener contentsOpener = Substitute.For<IUnlockedContentsOpener>();

			contentsOpener
				.OpenUnlocked(Arg.Any<FileDto>(), Arg.Any<byte[]>())
				.Returns(HiddenValueFactory.CreateContents());

			builder.RegisterInstance(contentsOpener);

			builder.RegisterInstance(HiddenValueFactory.CreateHiddenValueRequest(key: key, position: position));

			builder.RegisterInstance(new byte[10]);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		StoredHiddenValue sut = mock.Create<StoredHiddenValue>();

		// Act
		string? value = sut.Open();

		// Assert
		value
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="StoredHiddenValue.Open" />: the opened contents are wiped, those that cannot be parsed too.
	/// </summary>
	[Test]
	public void Open_Wipes_The_Contents([Values] bool isBroken)
	{
		// Arrange
		byte[] contents = isBroken ? "[{"u8.ToArray() : HiddenValueFactory.CreateContents();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IUnlockedContentsOpener contentsOpener = Substitute.For<IUnlockedContentsOpener>();

			contentsOpener
				.OpenUnlocked(Arg.Any<FileDto>(), Arg.Any<byte[]>())
				.Returns(contents);

			builder.RegisterInstance(contentsOpener);

			builder.RegisterInstance(HiddenValueFactory.CreateHiddenValueRequest());

			builder.RegisterInstance(new byte[10]);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		StoredHiddenValue sut = mock.Create<StoredHiddenValue>();

		// Act
		_ = sut.Open();

		// Assert
		contents
			.Should()
			.OnlyContain(static x => x == 0);
	}
	#endregion
}
