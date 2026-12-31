using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.ContentSearch.Services;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Documents.Editor.Messages;
using DataOrganizer.Documents.Editor.Services;
using DataOrganizer.Documents.Notes.Interfaces;
using DataOrganizer.Documents.Notes.Messages;
using DataOrganizer.Documents.UnitTests.Editor.TestHelpers.Factories;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Factories;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Enums;
using DataOrganizer.Hierarchy.Interfaces;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using NSubstitute;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace DataOrganizer.Documents.UnitTests.ContentSearch.Services;

/// <summary>
/// Tests of <see cref="MatchOpener" /> type.
/// </summary>
[TestFixture]
internal sealed class MatchOpenerTests
{
	#region Methods
	/// <summary>
	/// <see cref="MatchOpener.Open" />: a file that is encrypted, open in the operating system or deleted does not open, and no
	/// place is kept for its next opening.
	/// </summary>
	[TestCase(EncryptionStatus.Encrypted, false, true)]
	[TestCase(EncryptionStatus.None, true, true)]
	[TestCase(EncryptionStatus.None, false, false)]
	public void Open_Leaves_A_File_That_Cannot_Be_Shown_Alone(
		EncryptionStatus status,
		bool isExecuting,
		bool isInTree)
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto(isExecuting: isExecuting, encryptionStatus: status);

		StrongReferenceMessenger messenger = new();

		List<FileDto> opened = [];

		messenger.Register<OpenAtTargetMessage>(this, (_, message) => opened.Add(message.File));

		EditorTargetStore targets = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ObservableCollection<ExplorerItemDtoBase> hierarchy = isInTree ? [file] : [];

			ISessionHierarchy sessionHierarchy = Substitute.For<ISessionHierarchy>();

			sessionHierarchy
				.Hierarchy
				.Returns(hierarchy);

			builder.RegisterInstance<IEditorTargetRecorder>(targets);

			builder.RegisterInstance<IMessenger>(messenger);

			builder.RegisterInstance(sessionHierarchy);
		});

		MatchOpener sut = mock.Create<MatchOpener>();

		// Act
		sut.Open(file, EditorTargetFactory.CreateRecordTarget());

		// Assert
		opened
			.Should()
			.BeEmpty();

		targets.Take(file.Id)
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="MatchOpener.Open" />: the place of the match is there by the time the file is asked to open.
	/// </summary>
	[TestCase(EncryptionStatus.None)]
	[TestCase(EncryptionStatus.Decrypted)]
	public void Open_Opens_The_File_At_The_Match(EncryptionStatus status)
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto(encryptionStatus: status);

		RecordTarget target = EditorTargetFactory.CreateRecordTarget();

		List<EditorTargetBase?> taken = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			StrongReferenceMessenger messenger = new();

			EditorTargetStore targets = new();

			messenger.Register<OpenAtTargetMessage>(this, (_, message) => taken.Add(targets.Take(message.File.Id)));

			ISessionHierarchy sessionHierarchy = Substitute.For<ISessionHierarchy>();

			sessionHierarchy
				.Hierarchy
				.Returns([file]);

			builder.RegisterInstance<IEditorTargetRecorder>(targets);

			builder.RegisterInstance<IMessenger>(messenger);

			builder.RegisterInstance(sessionHierarchy);
		});

		MatchOpener sut = mock.Create<MatchOpener>();

		// Act
		sut.Open(file, target);

		// Assert
		taken
			.Should()
			.Equal(target);
	}

	/// <summary>
	/// <see cref="MatchOpener.OpenNote" />: an object that is encrypted or deleted is not shown, and its note is not read.
	/// </summary>
	[TestCase(EncryptionStatus.Encrypted, true)]
	[TestCase(EncryptionStatus.None, false)]
	public void OpenNote_Leaves_An_Object_That_Cannot_Be_Shown_Alone(EncryptionStatus status, bool isInTree)
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto(encryptionStatus: status, note: [1]);

		StrongReferenceMessenger messenger = new();

		List<object> sent = [];

		messenger.Register<ShowInEditorMessage>(this, (_, message) => sent.Add(message));

		messenger.Register<ShowNoteMessage>(this, (_, message) => sent.Add(message));

		INoteCipher noteCipher = Substitute.For<INoteCipher>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ObservableCollection<ExplorerItemDtoBase> hierarchy = isInTree ? [folder] : [];

			ISessionHierarchy sessionHierarchy = Substitute.For<ISessionHierarchy>();

			sessionHierarchy
				.Hierarchy
				.Returns(hierarchy);

			builder.RegisterInstance<IMessenger>(messenger);

			builder.RegisterInstance(noteCipher);

			builder.RegisterInstance(sessionHierarchy);
		});

		MatchOpener sut = mock.Create<MatchOpener>();

		// Act
		sut.OpenNote(
			folder,
			TextQueryFactory.CreateTextQuery(),
			offset: 0);

		// Assert
		noteCipher
			.DidNotReceive()
			.Decode(folder);

		sent
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="MatchOpener.OpenNote" />: the note opens at its match nearest to the place it was found at; an object whose
	/// note holds none any more is only shown.
	/// </summary>
	[TestCase("needle and needle", 11, 11)]
	[TestCase("needle and needle", 3, 0)]
	[TestCase("edited", 0, null)]
	[TestCase(null, 0, null)]
	public void OpenNote_Opens_The_Note_At_The_Nearest_Match(
		string? note,
		int offset,
		int? expectedStart)
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		StrongReferenceMessenger messenger = new();

		List<object> sent = [];

		messenger.Register<ShowInEditorMessage>(this, (_, message) => sent.Add(message));

		messenger.Register<ShowNoteMessage>(this, (_, message) => sent.Add(message));

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INoteCipher noteCipher = Substitute.For<INoteCipher>();

			ISessionHierarchy sessionHierarchy = Substitute.For<ISessionHierarchy>();

			noteCipher
				.Decode(folder)
				.Returns(note);

			sessionHierarchy
				.Hierarchy
				.Returns([folder]);

			builder.RegisterInstance<IMessenger>(messenger);

			builder.RegisterInstance(noteCipher);

			builder.RegisterInstance(sessionHierarchy);
		});

		MatchOpener sut = mock.Create<MatchOpener>();

		object expected = expectedStart is { } start
			? new ShowNoteMessage
			{
				ItemId = folder.Id,
				Length = "needle".Length,
				Start = start
			}
			: new ShowInEditorMessage(folder.Id);

		// Act
		sut.OpenNote(
			folder,
			TextQueryFactory.CreateTextQuery(),
			offset);

		// Assert
		sent
			.Should()
			.Equal(expected);
	}
	#endregion
}
