using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Database.Entities.Models;
using DataOrganizer.Database.Repository.Dto;
using DataOrganizer.Database.Repository.Enums;
using DataOrganizer.Database.Repository.Exceptions;
using DataOrganizer.Database.Repository.Interfaces;
using DataOrganizer.Database.Repository.Interfaces.Database;
using DataOrganizer.Database.Repository.Services;
using DataOrganizer.Database.Repository.Services.Database;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Enums;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Security.Dto;
using DataOrganizer.Security.Enums;
using DataOrganizer.Security.Services;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Threading.Enums;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.Shared.UnitTests.Threading.TestHelpers.Fakes;
using DataOrganizer.TestSupport.Common;
using DataOrganizer.TestSupport.Database;
using DataOrganizer.TestSupport.Models;
using DynamicData.Binding;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NSubstitute.ReceivedExtensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DataOrganizer.Security.UnitTests.Services;

/// <summary>
/// Tests of <see cref="EncryptedContentWriter" /> type.
/// </summary>
[TestFixture]
internal sealed class EncryptedContentWriterTests
{
	#region Methods
	/// <summary>
	/// <see cref="EncryptedContentWriter.UpdateDatabaseAsync" />: a write that throws answers ExceptionThrown and shows an error.
	/// </summary>
	[Test]
	public async Task UpdateDatabaseAsync_Answers_ExceptionThrown_When_The_Write_Throws()
	{
		// Arrange
		UpdateDatabaseParameters parameters = new()
		{
			Contents = [],
			EncryptedDek = RandomValues.CreateBytes(10),
			Files = [],
			Folder = ItemDtoFactory.CreateFolderDto(),
			NewStatus = default,
			Notes = []
		};

		INotificationService notification = Substitute.For<INotificationService>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			dbAccess
				.UpdateProtectionAsync(Arg.Any<ProtectionUpdate>())
				.ThrowsAsync(new InvalidOperationException());

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance(notification);

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		EncryptedContentWriter sut = mock.Create<EncryptedContentWriter>();

		// Act
		UpdateDatabaseOutcome result = await sut.UpdateDatabaseAsync(parameters);

		// Assert
		result
			.Should()
			.Be(UpdateDatabaseOutcome.ExceptionThrown);

		notification
			.Received(1)
			.ShowErrorSnackbar(Arg.Any<string>(), Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="EncryptedContentWriter.UpdateDatabaseAsync" />: the new status and note reach the objects only inside the
	/// action handed to the dispatcher.
	/// </summary>
	[Test]
	public async Task UpdateDatabaseAsync_Applies_The_Changes_Through_The_Dispatcher()
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		UpdateDatabaseParameters parameters = new()
		{
			Contents = [],
			EncryptedDek = RandomValues.CreateBytes(10),
			Files = [],
			Folder = folder,
			NewStatus = EncryptionStatus.Encrypted,
			Notes =
			[
				new NoteUpdate
				{
					Id = folder.Id,
					Kind = EntityKind.Folder,
					Note = RandomValues.CreateBytes(10)
				}
			]
		};

		bool isPosting = false;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDispatcherAccessor dispatcher = Substitute.For<IDispatcherAccessor>();

			dispatcher
				.PostAsync(Arg.Any<Action>(), Arg.Any<UiPriority>())
				.Returns(x =>
				{
					isPosting = true;

					x.Arg<Action>()();

					isPosting = false;

					return Task.CompletedTask;
				});

			builder.RegisterInstance(dispatcher);

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		EncryptedContentWriter sut = mock.Create<EncryptedContentWriter>();

		List<bool> changedWhilePosting = [];

		using IDisposable changes = folder
			.WhenAnyPropertyChanged()
			.Subscribe(_ => changedWhilePosting.Add(isPosting));

		// Act
		await sut.UpdateDatabaseAsync(parameters);

		// Assert
		changedWhilePosting
			.Should()
			.Equal(true, true);
	}

	/// <summary>
	/// <see cref="EncryptedContentWriter.UpdateDatabaseAsync" />: returns Done and applies the new status to the folder and all files.
	/// </summary>
	[Test]
	public async Task UpdateDatabaseAsync_Applies_The_New_Status_To_Folder_And_Files([Values] EncryptionStatus newStatus)
	{
		// Arrange
		using TestDatabase database = new();

		EncryptionStatus randomStatus = RandomValues.CreateEnumValueExcept(newStatus);

		FolderDto folder = ItemDtoFactory.CreateFolderDto(encryptionStatus: randomStatus);

		FileDto[] files = [.. ItemDtoFactory.CreateFileDtos(5, encryptionStatus: randomStatus)];

		UpdateDatabaseParameters parameters = new()
		{
			Contents = [],
			EncryptedDek = RandomValues.CreateBytes(10),
			Files = files,
			Folder = folder,
			NewStatus = newStatus,
			Notes = []
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(database.Context);

			builder
				.RegisterType<DbAccess>()
				.As<IDbAccess>();

			builder
				.RegisterType<DbContextService>()
				.As<IDbContextService>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();

			builder
				.RegisterType<FolderRepository>()
				.As<IFolderRepository>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		EncryptedContentWriter sut = mock.Create<EncryptedContentWriter>();

		// Act
		UpdateDatabaseOutcome result = await sut.UpdateDatabaseAsync(parameters);

		// Assert
		result
			.Should()
			.Be(UpdateDatabaseOutcome.Saved);

		parameters.Folder.EncryptionStatus
			.Should()
			.Be(newStatus);

		parameters.Files.Select(x => x.EncryptionStatus)
			.Should()
			.OnlyContain(x => x == newStatus);
	}

	/// <summary>
	/// <see cref="EncryptedContentWriter.UpdateDatabaseAsync" />: a write the database turns down answers SaveFailed and shows
	/// an error.
	/// </summary>
	[Test]
	public async Task UpdateDatabaseAsync_Cannot_Save_In_Database()
	{
		// Arrange
		UpdateDatabaseParameters parameters = new()
		{
			Contents = [],
			EncryptedDek = null,
			Files = [],
			Folder = ItemDtoFactory.CreateFolderDto(),
			NewStatus = default,
			Notes = []
		};

		INotificationService notification = Substitute.For<INotificationService>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			dbAccess
				.UpdateProtectionAsync(Arg.Any<ProtectionUpdate>())
				.ThrowsAsync(new DatabaseNotWritableException(DbConnectionStatus.FileUnreadable, nameof(IDbAccess)));

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance(notification);

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		EncryptedContentWriter sut = mock.Create<EncryptedContentWriter>();

		// Act
		UpdateDatabaseOutcome result = await sut.UpdateDatabaseAsync(parameters);

		// Assert
		result
			.Should()
			.Be(UpdateDatabaseOutcome.SaveFailed);

		notification
			.Received(1)
			.ShowErrorSnackbar(Arg.Any<string>(), Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="EncryptedContentWriter.UpdateDatabaseAsync" />: the objects of the tree that the database dates, the files
	/// with new contents and the folders with new notes, get the same date; the rest keep theirs.
	/// </summary>
	[Test]
	public async Task UpdateDatabaseAsync_Dates_The_Changed_Objects_Of_The_Tree()
	{
		// Arrange
		DateTime before = new(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);

		FolderDto notedFolder = ItemDtoFactory.CreateFolderDto();

		FolderDto unnotedFolder = ItemDtoFactory.CreateFolderDto();

		FolderDto keeper = ItemDtoFactory.CreateFolderDto(children: [notedFolder, unnotedFolder]);

		FileDto changed = ItemDtoFactory.CreateFileDto();

		FileDto unchanged = ItemDtoFactory.CreateFileDto();

		ExplorerItemDtoBase[] objects = [keeper, notedFolder, unnotedFolder, changed, unchanged];

		objects.ForEach(x => x.UpdatedAt = before);

		UpdateDatabaseParameters parameters = new()
		{
			Contents =
			[
				new ValidatedContents
				{
					Contents = RandomValues.CreateBytes(10),
					Id = changed.Id,
					IsValid = true
				}
			],
			EncryptedDek = RandomValues.CreateBytes(10),
			Files = [changed, unchanged],
			Folder = keeper,
			NewStatus = EncryptionStatus.Encrypted,
			Notes =
			[
				new NoteUpdate
				{
					Id = notedFolder.Id,
					Kind = EntityKind.Folder,
					Note = RandomValues.CreateBytes(10)
				}
			]
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero));

			time.SetLocalTimeZone(TestTimeZone.AheadOfUtc);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		EncryptedContentWriter sut = mock.Create<EncryptedContentWriter>();

		// Act
		UpdateDatabaseOutcome result = await sut.UpdateDatabaseAsync(parameters);

		// Assert
		result
			.Should()
			.Be(UpdateDatabaseOutcome.Saved);

		DateTime now = new(2026, 12, 10, 12, 0, 0);

		objects.Select(x => x.UpdatedAt)
			.Should()
			.Equal(before, now, before, now, before);
	}

	/// <summary>
	/// <see cref="EncryptedContentWriter.UpdateDatabaseAsync" />: the processed notes are persisted and applied to the objects.
	/// </summary>
	[Test]
	public async Task UpdateDatabaseAsync_Saves_Notes()
	{
		// Arrange
		using TestDatabase database = new();

		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		FolderDto subfolder = ItemDtoFactory.CreateFolderDto();

		folder
			.Children
			.Add(subfolder);

		FileDto file = ItemDtoFactory.CreateFileDto();

		byte[] folderNote = RandomValues.CreateBytes(10);

		byte[] subfolderNote = RandomValues.CreateBytes(10);

		byte[] fileNote = RandomValues.CreateBytes(10);

		UpdateDatabaseParameters parameters = new()
		{
			Contents =
			[
				new ValidatedContents
				{
					Contents = RandomValues.CreateBytes(10),
					Id = file.Id,
					IsValid = true
				}
			],
			EncryptedDek = RandomValues.CreateBytes(10),
			Files = [file],
			Folder = folder,
			NewStatus = EncryptionStatus.Encrypted,
			Notes =
			[
				new NoteUpdate
				{
					Id = folder.Id,
					Kind = EntityKind.Folder,
					Note = folderNote
				},
				new NoteUpdate
				{
					Id = subfolder.Id,
					Kind = EntityKind.Folder,
					Note = subfolderNote
				},
				new NoteUpdate
				{
					Id = file.Id,
					Kind = EntityKind.File,
					Note = fileNote
				}
			]
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(database.Context);

			builder
				.RegisterType<DbAccess>()
				.As<IDbAccess>();

			builder
				.RegisterType<DbContextService>()
				.As<IDbContextService>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();

			builder
				.RegisterType<FileRepository>()
				.As<IFileRepository>();

			builder
				.RegisterType<FolderRepository>()
				.As<IFolderRepository>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		IDbAccess dbAccess = mock.Create<IDbAccess>();

		await dbAccess.AddFoldersAsync(
		[
			EntityFactory.CreateFolder(id: folder.Id),
			EntityFactory.CreateFolder(id: subfolder.Id, parentId: folder.Id)
		]);

		await dbAccess.AddFilesAsync([EntityFactory.CreateFile(id: file.Id, parentId: folder.Id)]);

		EncryptedContentWriter sut = mock.Create<EncryptedContentWriter>();

		// Act
		UpdateDatabaseOutcome result = await sut.UpdateDatabaseAsync(parameters);

		// Assert
		result
			.Should()
			.Be(UpdateDatabaseOutcome.Saved);

		folder.Note
			.Should()
			.BeSameAs(folderNote);

		subfolder.Note
			.Should()
			.BeSameAs(subfolderNote);

		file.Note
			.Should()
			.BeSameAs(fileNote);

		FolderEntity[] folders = await dbAccess.GetAllFoldersAsync();

		FileEntity[] files = await dbAccess.GetAllFilesAsync(OptionalFileProperties.None);

		ExplorerItemBase[] stored = [.. folders, .. files];

		stored.ToDictionary(static x => x.Id, static x => x.Note)
			.Should()
			.BeEquivalentTo(new Dictionary<Guid, byte[]?>
			{
				[file.Id] = fileNote,
				[folder.Id] = folderNote,
				[subfolder.Id] = subfolderNote
			});
	}

	/// <summary>
	/// <see cref="EncryptedContentWriter.UpdateDatabaseAsync" />: a replaced note is wiped, and an object without a note
	/// update keeps its note.
	/// </summary>
	[Test]
	public async Task UpdateDatabaseAsync_Wipes_The_Replaced_Note_And_Keeps_A_Note_Without_An_Update()
	{
		// Arrange
		byte[] replacedNote = RandomValues.CreateBytes(10);

		byte[] keptNote = RandomValues.CreateBytes(10);

		byte[] newNote = RandomValues.CreateBytes(10);

		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		folder.Note = replacedNote;

		FileDto file = ItemDtoFactory.CreateFileDto();

		file.Note = keptNote;

		UpdateDatabaseParameters parameters = new()
		{
			Contents = [],
			EncryptedDek = RandomValues.CreateBytes(10),
			Files = [file],
			Folder = folder,
			NewStatus = EncryptionStatus.Encrypted,
			Notes =
			[
				new NoteUpdate
				{
					Id = folder.Id,
					Kind = EntityKind.Folder,
					Note = newNote
				}
			]
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		EncryptedContentWriter sut = mock.Create<EncryptedContentWriter>();

		// Act
		await sut.UpdateDatabaseAsync(parameters);

		// Assert
		folder.Note
			.Should()
			.BeSameAs(newNote);

		replacedNote
			.Should()
			.OnlyContain(x => x == 0);

		file.Note
			.Should()
			.BeSameAs(keptNote);
	}

	/// <summary>
	/// <see cref="EncryptedContentWriter.UpdateDatabaseAsync" />: the new contents, the notes and the wrapped key reach the
	/// database, and what changes gets the date of the write. A file note goes in only with the contents of its file.
	/// </summary>
	[Test]
	public async Task UpdateDatabaseAsync_Writes_The_Contents_The_Key_And_The_Dates()
	{
		// Arrange
		using TestDatabase database = new();

		// The database keeps dates to the second.
		DateTime before = new(2020, 1, 2, 3, 4, 5);

		byte[] oldContents = RandomValues.CreateBytes(10);

		byte[] oldNote = RandomValues.CreateBytes(10);

		FolderEntity keeper = EntityFactory.CreateFolder(encryptedDek: RandomValues.CreateBytes(10), note: oldNote);

		FolderEntity subfolder = EntityFactory.CreateFolder(parentId: keeper.Id, note: oldNote);

		FileEntity noted = EntityFactory.CreateFile(contents: oldContents, parentId: keeper.Id, note: oldNote);

		FileEntity unnoted = EntityFactory.CreateFile(contents: oldContents, parentId: subfolder.Id, note: oldNote);

		FileEntity untouched = EntityFactory.CreateFile(contents: oldContents, parentId: subfolder.Id, note: oldNote);

		ExplorerItemBase[] entities = [keeper, subfolder, noted, unnoted, untouched];

		entities.ForEach(x => x.UpdatedAt = before);

		FolderDto keeperDto = ItemDtoFactory.CreateFolderDto(id: keeper.Id);

		keeperDto
			.Children
			.Add(ItemDtoFactory.CreateFolderDto(id: subfolder.Id));

		byte[] encryptedDek = RandomValues.CreateBytes(10);

		byte[] notedContents = RandomValues.CreateBytes(10);

		byte[] unnotedContents = RandomValues.CreateBytes(10);

		byte[] subfolderNote = RandomValues.CreateBytes(10);

		byte[] notedNote = RandomValues.CreateBytes(10);

		UpdateDatabaseParameters parameters = new()
		{
			Contents =
			[
				new ValidatedContents
				{
					Contents = notedContents,
					Id = noted.Id,
					IsValid = true
				},
				new ValidatedContents
				{
					Contents = unnotedContents,
					Id = unnoted.Id,
					IsValid = true
				}
			],
			EncryptedDek = encryptedDek,
			Files =
			[
				ItemDtoFactory.CreateFileDto(id: noted.Id),
				ItemDtoFactory.CreateFileDto(id: unnoted.Id),
				ItemDtoFactory.CreateFileDto(id: untouched.Id)
			],
			Folder = keeperDto,
			NewStatus = EncryptionStatus.Encrypted,
			Notes =
			[
				new NoteUpdate
				{
					Id = subfolder.Id,
					Kind = EntityKind.Folder,
					Note = subfolderNote
				},
				new NoteUpdate
				{
					Id = noted.Id,
					Kind = EntityKind.File,
					Note = notedNote
				},
				new NoteUpdate
				{
					Id = untouched.Id,
					Kind = EntityKind.File,
					Note = RandomValues.CreateBytes(10)
				}
			]
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero));

			time.SetLocalTimeZone(TestTimeZone.AheadOfUtc);

			builder.RegisterInstance(database.Context);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<DbAccess>()
				.As<IDbAccess>();

			builder
				.RegisterType<DbContextService>()
				.As<IDbContextService>();

			builder
				.RegisterType<FileRepository>()
				.As<IFileRepository>();

			builder
				.RegisterType<FolderRepository>()
				.As<IFolderRepository>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		IDbAccess dbAccess = mock.Create<IDbAccess>();

		await dbAccess.AddFoldersAsync([keeper, subfolder]);

		await dbAccess.AddFilesAsync([noted, unnoted, untouched]);

		EncryptedContentWriter sut = mock.Create<EncryptedContentWriter>();

		// Act
		UpdateDatabaseOutcome result = await sut.UpdateDatabaseAsync(parameters);

		// Assert
		result
			.Should()
			.Be(UpdateDatabaseOutcome.Saved);

		DateTime now = new(2026, 12, 10, 12, 0, 0);

		FolderEntity[] folders = await dbAccess.GetAllFoldersAsync();

		folders
			.Should()
			.BeEquivalentTo(
			[
				new
				{
					EncryptedDek = (byte[]?)encryptedDek,
					keeper.Id,
					Note = oldNote,
					UpdatedAt = before
				},
				new
				{
					EncryptedDek = (byte[]?)null,
					subfolder.Id,
					Note = subfolderNote,
					UpdatedAt = now
				}
			]);

		FileEntity[] files = await dbAccess.GetAllFilesAsync(OptionalFileProperties.Contents);

		files
			.Should()
			.BeEquivalentTo(
			[
				new
				{
					Contents = notedContents,
					noted.Id,
					Note = notedNote,
					UpdatedAt = now
				},
				new
				{
					Contents = unnotedContents,
					unnoted.Id,
					Note = oldNote,
					UpdatedAt = now
				},
				new
				{
					Contents = oldContents,
					untouched.Id,
					Note = oldNote,
					UpdatedAt = before
				}
			]);
	}
	#endregion
}
