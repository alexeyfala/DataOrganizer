using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.ContentSearch.Services;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Documents.Editor.Messages;
using DataOrganizer.Documents.Editor.Services;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Documents.UnitTests.ContentSearch.TestHelpers.Factories;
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
		sut.Open(
			file,
			SearchResultFactory.CreateTextMatch(),
			TextQueryFactory.CreateTextQuery());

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

		TextQuery query = TextQueryFactory.CreateTextQuery();

		List<TextTarget?> taken = [];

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
		sut.Open(
			file,
			SearchResultFactory.CreateTextMatch(offset: 12),
			query);

		// Assert
		taken
			.Should()
			.Equal(new TextTarget
			{
				Offset = 12,
				Query = query
			});
	}
	#endregion
}
