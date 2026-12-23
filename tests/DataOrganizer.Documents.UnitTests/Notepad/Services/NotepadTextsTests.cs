using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using DataOrganizer.Documents.Editor.Helpers;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Documents.Editor.Services;
using DataOrganizer.Documents.Notepad.Interfaces;
using DataOrganizer.Documents.Notepad.Services;
using DataOrganizer.Infrastructure.Notifications.Constants;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.Shared.UnitTests.Threading.TestHelpers.Fakes;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using System;
using System.Linq;
using System.Reactive;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Text;

namespace DataOrganizer.Documents.UnitTests.Notepad.Services;

/// <summary>
/// Tests of <see cref="NotepadTexts" /> type.
/// </summary>
[TestFixture]
internal sealed class NotepadTextsTests
{
	#region Methods
	/// <summary>
	/// <see cref="NotepadTexts.Erase" />: the text of a closed tab is erased from the disk.
	/// </summary>
	[Test]
	public void Erase_Erases_The_Text_Of_The_Tab()
	{
		// Arrange
		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			tab
				.FileName
				.Returns("notes.txt");

			builder.RegisterInstance(textFiles);
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		// Act
		sut.Erase(tab);

		// Assert
		textFiles
			.Received(1)
			.Erase("notes.txt");
	}

	/// <summary>
	/// <see cref="NotepadTexts.Erase" />: the file of a text that cannot be read stays on the disk.
	/// </summary>
	[Test]
	public void Erase_Keeps_The_File_Of_A_Text_That_Cannot_Be_Read()
	{
		// Arrange
		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			tab
				.IsReadOnly
				.Returns(true);

			tab
				.FileName
				.Returns("notes.txt");

			builder.RegisterInstance(textFiles);
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		// Act
		sut.Erase(tab);

		// Assert
		textFiles
			.DidNotReceive()
			.Erase(Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="NotepadTexts.Follow" />: a new tab, which has nothing on the disk to read, shows its encoding.
	/// </summary>
	[Test]
	public void Follow_Refreshes_The_Encoding_Of_The_Tab()
	{
		// Arrange
		IEncodedDocument editor = Substitute.For<IEncodedDocument>();

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(_ =>
		{
			DocumentCodec codec = new();

			// A new tab is in UTF-8.
			codec.Read([], Encoding.UTF8.WebName);

			IDocumentText document = Substitute.For<IDocumentText>();

			// An unstubbed observable gives a value at once, which would be a change of the text.
			document
				.Changed
				.Returns(Observable.Never<Unit>());

			editor
				.Codec
				.Returns(codec);

			editor
				.Document
				.Returns(document);

			tab
				.Editor
				.Returns(editor);
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		// Act
		sut.Follow(tab);

		// Assert
		editor
			.Received()
			.RefreshEncoding();
	}

	/// <summary>
	/// <see cref="NotepadTexts.Follow" />: a write that keeps failing is reported once.
	/// </summary>
	[Test]
	public void Follow_Reports_A_Failed_Write_Once()
	{
		// Arrange
		using Subject<Unit> changes = new();

		Action? write = null;

		INotificationService notification = Substitute.For<INotificationService>();

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			DocumentCodec codec = new();

			// A new tab is in UTF-8.
			codec.Read([], Encoding.UTF8.WebName);

			IDocumentText document = Substitute.For<IDocumentText>();

			IEncodedDocument editor = Substitute.For<IEncodedDocument>();

			INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

			ITypingPauseFactory typingPauseFactory = Substitute.For<ITypingPauseFactory>();

			document
				.Changed
				.Returns(changes);

			document
				.Text
				.Returns("Text");

			editor
				.Codec
				.Returns(codec);

			editor
				.Document
				.Returns(document);

			textFiles
				.Write("notes.txt", Arg.Any<byte[]>())
				.Returns(false);

			tab
				.Editor
				.Returns(editor);

			tab
				.FileName
				.Returns("notes.txt");

			typingPauseFactory
				.Create(Arg.Do<Action>(x => write = x))
				.Returns(Substitute.For<ITypingPause>());

			builder.RegisterInstance(notification);

			builder.RegisterInstance(textFiles);

			builder.RegisterInstance(typingPauseFactory);
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		sut.Follow(tab);

		changes.OnNext(Unit.Default);

		// Act
		write!();

		// Assert
		notification
			.Received(1)
			.ShowErrorSnackbar(Arg.Any<string>(), SnackbarHostIdentifiers.Notepad);
	}

	/// <summary>
	/// <see cref="NotepadTexts.Follow" />: a write that fails again after one that succeeded is reported again.
	/// </summary>
	[Test]
	public void Follow_Reports_A_Failure_After_A_Write_That_Succeeded()
	{
		// Arrange
		using Subject<Unit> changes = new();

		Action? write = null;

		INotificationService notification = Substitute.For<INotificationService>();

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			DocumentCodec codec = new();

			// A new tab is in UTF-8.
			codec.Read([], Encoding.UTF8.WebName);

			IDocumentText document = Substitute.For<IDocumentText>();

			IEncodedDocument editor = Substitute.For<IEncodedDocument>();

			INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

			ITypingPauseFactory typingPauseFactory = Substitute.For<ITypingPauseFactory>();

			document
				.Changed
				.Returns(changes);

			document
				.Text
				.Returns("Text");

			editor
				.Codec
				.Returns(codec);

			editor
				.Document
				.Returns(document);

			textFiles
				.Write("notes.txt", Arg.Any<byte[]>())
				.Returns(false, true, false);

			tab
				.Editor
				.Returns(editor);

			tab
				.FileName
				.Returns("notes.txt");

			typingPauseFactory
				.Create(Arg.Do<Action>(x => write = x))
				.Returns(Substitute.For<ITypingPause>());

			builder.RegisterInstance(notification);

			builder.RegisterInstance(textFiles);

			builder.RegisterInstance(typingPauseFactory);
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		sut.Follow(tab);

		changes.OnNext(Unit.Default);

		write!();

		// Act
		write!();

		// Assert
		notification
			.Received(2)
			.ShowErrorSnackbar(Arg.Any<string>(), SnackbarHostIdentifiers.Notepad);
	}

	/// <summary>
	/// <see cref="NotepadTexts.Follow" />: a write that succeeds is not reported.
	/// </summary>
	[Test]
	public void Follow_Reports_Nothing_For_A_Write_That_Succeeded()
	{
		// Arrange
		using Subject<Unit> changes = new();

		Action? write = null;

		INotificationService notification = Substitute.For<INotificationService>();

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			DocumentCodec codec = new();

			// A new tab is in UTF-8.
			codec.Read([], Encoding.UTF8.WebName);

			IDocumentText document = Substitute.For<IDocumentText>();

			IEncodedDocument editor = Substitute.For<IEncodedDocument>();

			INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

			ITypingPauseFactory typingPauseFactory = Substitute.For<ITypingPauseFactory>();

			document
				.Changed
				.Returns(changes);

			document
				.Text
				.Returns("Text");

			editor
				.Codec
				.Returns(codec);

			editor
				.Document
				.Returns(document);

			textFiles
				.Write("notes.txt", Arg.Any<byte[]>())
				.Returns(true);

			tab
				.Editor
				.Returns(editor);

			tab
				.FileName
				.Returns("notes.txt");

			typingPauseFactory
				.Create(Arg.Do<Action>(x => write = x))
				.Returns(Substitute.For<ITypingPause>());

			builder.RegisterInstance(notification);

			builder.RegisterInstance(textFiles);

			builder.RegisterInstance(typingPauseFactory);
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		sut.Follow(tab);

		changes.OnNext(Unit.Default);

		// Act
		write!();

		// Assert
		notification
			.DidNotReceive()
			.ShowErrorSnackbar(Arg.Any<string>(), Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="NotepadTexts.Follow" />: a new tab gets its file at once, with its empty text.
	/// </summary>
	[Test]
	public void Follow_Writes_The_Empty_Text_At_Once()
	{
		// Arrange
		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			DocumentCodec codec = new();

			// A new tab is in UTF-8.
			codec.Read([], Encoding.UTF8.WebName);

			IDocumentText document = Substitute.For<IDocumentText>();

			IEncodedDocument editor = Substitute.For<IEncodedDocument>();

			// An unstubbed observable gives a value at once, which would be a change of the text.
			document
				.Changed
				.Returns(Observable.Never<Unit>());

			editor
				.Codec
				.Returns(codec);

			editor
				.Document
				.Returns(document);

			tab
				.Editor
				.Returns(editor);

			tab
				.FileName
				.Returns("notes.txt");

			builder.RegisterInstance(textFiles);
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		// Act
		sut.Follow(tab);

		// Assert
		textFiles
			.Received(1)
			.Write("notes.txt", Arg.Is<byte[]>(x => x.Length == 0));
	}

	/// <summary>
	/// <see cref="NotepadTexts.Follow" />: the text of a new tab is written in its encoding once typing pauses.
	/// </summary>
	[Test]
	public void Follow_Writes_The_Text_When_Typing_Pauses()
	{
		// Arrange
		using Subject<Unit> changes = new();

		Action? write = null;

		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			DocumentCodec codec = new();

			// A new tab is in UTF-8.
			codec.Read([], Encoding.UTF8.WebName);

			IDocumentText document = Substitute.For<IDocumentText>();

			IEncodedDocument editor = Substitute.For<IEncodedDocument>();

			ITypingPauseFactory typingPauseFactory = Substitute.For<ITypingPauseFactory>();

			document
				.Changed
				.Returns(changes);

			document
				.Text
				.Returns(string.Empty, "Text");

			editor
				.Codec
				.Returns(codec);

			editor
				.Document
				.Returns(document);

			tab
				.Editor
				.Returns(editor);

			tab
				.FileName
				.Returns("notes.txt");

			typingPauseFactory
				.Create(Arg.Do<Action>(x => write = x))
				.Returns(Substitute.For<ITypingPause>());

			builder.RegisterInstance(textFiles);

			builder.RegisterInstance(typingPauseFactory);
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		sut.Follow(tab);

		changes.OnNext(Unit.Default);

		// Act
		write!();

		// Assert
		textFiles.Received(1).Write(
			"notes.txt",
			Arg.Is<byte[]>(x => x.SequenceEqual(Encoding.UTF8.GetBytes("Text"))));
	}

	/// <summary>
	/// <see cref="NotepadTexts.Forget" />: a write that waits for a pause in typing is dropped with the closed tab.
	/// </summary>
	[Test]
	public void Forget_Drops_The_Pending_Write()
	{
		// Arrange
		using Subject<Unit> changes = new();

		ITypingPause typingPause = Substitute.For<ITypingPause>();

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			DocumentCodec codec = new();

			// A new tab is in UTF-8.
			codec.Read([], Encoding.UTF8.WebName);

			IDocumentText document = Substitute.For<IDocumentText>();

			IEncodedDocument editor = Substitute.For<IEncodedDocument>();

			ITypingPauseFactory typingPauseFactory = Substitute.For<ITypingPauseFactory>();

			document
				.Changed
				.Returns(changes);

			editor
				.Codec
				.Returns(codec);

			editor
				.Document
				.Returns(document);

			tab
				.Editor
				.Returns(editor);

			typingPauseFactory
				.Create(Arg.Any<Action>())
				.Returns(typingPause);

			builder.RegisterInstance(typingPauseFactory);
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		sut.Follow(tab);

		changes.OnNext(Unit.Default);

		// Act
		sut.Forget(tab);

		// Assert
		typingPause
			.Received(1)
			.Dispose();
	}

	/// <summary>
	/// <see cref="NotepadTexts.Forget" />: the failed write of a tab is forgotten with it, so a tab followed again reports
	/// its next failure.
	/// </summary>
	[Test]
	public void Forget_Forgets_The_Failed_Write()
	{
		// Arrange
		INotificationService notification = Substitute.For<INotificationService>();

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			DocumentCodec codec = new();

			// A new tab is in UTF-8.
			codec.Read([], Encoding.UTF8.WebName);

			IDocumentText document = Substitute.For<IDocumentText>();

			IEncodedDocument editor = Substitute.For<IEncodedDocument>();

			INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

			// An unstubbed observable gives a value at once, which would be a change of the text.
			document
				.Changed
				.Returns(Observable.Never<Unit>());

			editor
				.Codec
				.Returns(codec);

			editor
				.Document
				.Returns(document);

			textFiles
				.Write("notes.txt", Arg.Any<byte[]>())
				.Returns(false);

			tab
				.Editor
				.Returns(editor);

			tab
				.FileName
				.Returns("notes.txt");

			builder.RegisterInstance(notification);

			builder.RegisterInstance(textFiles);
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		sut.Follow(tab);

		sut.Forget(tab);

		// Act
		sut.Follow(tab);

		// Assert
		notification
			.Received(2)
			.ShowErrorSnackbar(Arg.Any<string>(), SnackbarHostIdentifiers.Notepad);
	}

	/// <summary>
	/// <see cref="NotepadTexts.Forget" />: a change of the text of a closed tab puts no write off.
	/// </summary>
	[Test]
	public void Forget_Stops_Writing_The_Text()
	{
		// Arrange
		using Subject<Unit> changes = new();

		ITypingPauseFactory typingPauseFactory = Substitute.For<ITypingPauseFactory>();

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			DocumentCodec codec = new();

			// A new tab is in UTF-8.
			codec.Read([], Encoding.UTF8.WebName);

			IDocumentText document = Substitute.For<IDocumentText>();

			IEncodedDocument editor = Substitute.For<IEncodedDocument>();

			document
				.Changed
				.Returns(changes);

			editor
				.Codec
				.Returns(codec);

			editor
				.Document
				.Returns(document);

			tab
				.Editor
				.Returns(editor);

			builder.RegisterInstance(typingPauseFactory);
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		sut.Follow(tab);

		sut.Forget(tab);

		// Act
		changes.OnNext(Unit.Default);

		// Assert
		typingPauseFactory
			.DidNotReceive()
			.Create(Arg.Any<Action>());
	}

	/// <summary>
	/// <see cref="NotepadTexts.Load" />: a text that cannot be read is not written back, so a change puts no write off.
	/// </summary>
	[Test]
	public void Load_Does_Not_Follow_A_Text_That_Cannot_Be_Read()
	{
		// Arrange
		using Subject<Unit> changes = new();

		ITypingPauseFactory typingPauseFactory = Substitute.For<ITypingPauseFactory>();

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDocumentText document = Substitute.For<IDocumentText>();

			IEncodedDocument editor = Substitute.For<IEncodedDocument>();

			INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

			document
				.Changed
				.Returns(changes);

			editor
				.Document
				.Returns(document);

			// The file cannot be read: an unstubbed call gives an empty array.
			textFiles
				.Read("notes.txt")
				.Returns((byte[]?)null);

			tab
				.Editor
				.Returns(editor);

			tab
				.FileName
				.Returns("notes.txt");

			builder.RegisterInstance(textFiles);

			builder.RegisterInstance(typingPauseFactory);
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		sut.Load(tab);

		// Act
		changes.OnNext(Unit.Default);

		// Assert
		typingPauseFactory
			.DidNotReceive()
			.Create(Arg.Any<Action>());
	}

	/// <summary>
	/// <see cref="NotepadTexts.Load" />: a text that its encoding could not hold is in UTF-8 from then on.
	/// </summary>
	[Test]
	public void Load_Keeps_A_Text_In_Utf8_Once_Its_Encoding_Could_Not_Hold_It()
	{
		// Arrange
		DocumentCodec codec = new();

		using Subject<Unit> changes = new();

		Action? write = null;

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			byte[] contents = [.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes("Text")];

			IDocumentText document = Substitute.For<IDocumentText>();

			IEncodedDocument editor = Substitute.For<IEncodedDocument>();

			INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

			ITypingPauseFactory typingPauseFactory = Substitute.For<ITypingPauseFactory>();

			document
				.Changed
				.Returns(changes);

			// A lone surrogate, which UTF-16 cannot hold either.
			document
				.Text
				.Returns("Text\uD800");

			editor
				.Codec
				.Returns(codec);

			editor
				.Document
				.Returns(document);

			textFiles
				.Read("notes.txt")
				.Returns(contents);

			tab
				.Editor
				.Returns(editor);

			tab
				.FileName
				.Returns("notes.txt");

			typingPauseFactory
				.Create(Arg.Do<Action>(x => write = x))
				.Returns(Substitute.For<ITypingPause>());

			builder.RegisterInstance(textFiles);

			builder.RegisterInstance(typingPauseFactory);
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		sut.Load(tab);

		changes.OnNext(Unit.Default);

		// Act
		write!();

		// Assert
		codec.Encoding
			.Should()
			.Be(Encoding.UTF8.WebName);
	}

	/// <summary>
	/// <see cref="NotepadTexts.Load" />: a text in UTF-8 that holds a lone surrogate is written in UTF-8 as it is, with no
	/// switch of its encoding.
	/// </summary>
	[Test]
	public void Load_Keeps_The_Encoding_Of_A_Utf8_Text_With_A_Lone_Surrogate()
	{
		// Arrange
		using Subject<Unit> changes = new();

		Action? write = null;

		IEncodedDocument editor = Substitute.For<IEncodedDocument>();

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			DocumentCodec codec = new();

			IDocumentText document = Substitute.For<IDocumentText>();

			INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

			ITypingPauseFactory typingPauseFactory = Substitute.For<ITypingPauseFactory>();

			document
				.Changed
				.Returns(changes);

			// UTF-8 cannot hold a lone surrogate either.
			document
				.Text
				.Returns("Text\uD800");

			editor
				.Codec
				.Returns(codec);

			editor
				.Document
				.Returns(document);

			textFiles
				.Read("notes.txt")
				.Returns(Encoding.UTF8.GetBytes("Text"));

			tab
				.Editor
				.Returns(editor);

			tab
				.FileName
				.Returns("notes.txt");

			typingPauseFactory
				.Create(Arg.Do<Action>(x => write = x))
				.Returns(Substitute.For<ITypingPause>());

			builder.RegisterInstance(textFiles);

			builder.RegisterInstance(typingPauseFactory);
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		sut.Load(tab);

		changes.OnNext(Unit.Default);

		// Act
		write!();

		// Assert
		editor
			.DidNotReceive()
			.RefreshEncoding();
	}

	/// <summary>
	/// <see cref="NotepadTexts.Load" />: a file named after its tab keeps its name when the text is written.
	/// </summary>
	[Test]
	public void Load_Leaves_The_File_Of_A_Tab_Named_After_It()
	{
		// Arrange
		using Subject<Unit> changes = new();

		Action? write = null;

		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			DocumentCodec codec = new();

			IDocumentText document = Substitute.For<IDocumentText>();

			IEncodedDocument editor = Substitute.For<IEncodedDocument>();

			ITypingPauseFactory typingPauseFactory = Substitute.For<ITypingPauseFactory>();

			document
				.Changed
				.Returns(changes);

			document
				.Text
				.Returns("Changed");

			editor
				.Codec
				.Returns(codec);

			editor
				.Document
				.Returns(document);

			textFiles
				.Read("notes.txt")
				.Returns(Encoding.UTF8.GetBytes("Text"));

			tab
				.Editor
				.Returns(editor);

			tab.FileName = "notes.txt";

			tab.Name = "notes";

			typingPauseFactory
				.Create(Arg.Do<Action>(x => write = x))
				.Returns(Substitute.For<ITypingPause>());

			builder.RegisterInstance(textFiles);

			builder.RegisterInstance(typingPauseFactory);

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		sut.Load(tab);

		changes.OnNext(Unit.Default);

		// Act
		write!();

		// Assert
		textFiles
			.DidNotReceiveWithAnyArgs()
			.Rename(default!, default!);
	}

	/// <summary>
	/// <see cref="NotepadTexts.Load" />: a symbolic link is not read, and its tab is read-only.
	/// </summary>
	[Test]
	public void Load_Makes_The_Tab_Of_A_Link_Read_Only_Without_Reading_It()
	{
		// Arrange
		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			textFiles
				.IsLink("notes.txt")
				.Returns(true);

			// The link could be read, so only the check of the link keeps the tab closed.
			textFiles
				.Read("notes.txt")
				.Returns([1, 2, 3]);

			tab
				.FileName
				.Returns("notes.txt");

			builder.RegisterInstance(textFiles);
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		// Act
		sut.Load(tab);

		// Assert
		tab.IsReadOnly
			.Should()
			.BeTrue();

		textFiles
			.DidNotReceive()
			.Read(Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="NotepadTexts.Load" />: a file that cannot be read leaves the tab read-only.
	/// </summary>
	[Test]
	public void Load_Makes_The_Tab_Read_Only_When_Its_File_Cannot_Be_Read()
	{
		// Arrange
		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

			// An unstubbed call gives an empty array.
			textFiles
				.Read("notes.txt")
				.Returns((byte[]?)null);

			tab
				.FileName
				.Returns("notes.txt");

			builder.RegisterInstance(textFiles);
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		// Act
		sut.Load(tab);

		// Assert
		tab.IsReadOnly
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="NotepadTexts.Load" />: a tab whose file could not be opened before is open for editing once it opens.
	/// </summary>
	[Test]
	public void Load_Opens_A_Tab_For_Editing_Once_Its_File_Opens()
	{
		// Arrange
		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			DocumentCodec codec = new();

			IDocumentText document = Substitute.For<IDocumentText>();

			IEncodedDocument editor = Substitute.For<IEncodedDocument>();

			INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

			// An unstubbed observable gives a value at once, which would be a change of the text.
			document
				.Changed
				.Returns(Observable.Never<Unit>());

			editor
				.Codec
				.Returns(codec);

			editor
				.Document
				.Returns(document);

			textFiles
				.Read("notes.txt")
				.Returns(Encoding.UTF8.GetBytes("Text"));

			tab
				.Editor
				.Returns(editor);

			tab.FileName = "notes.txt";

			// The file could not be opened when the tab was read before.
			tab.IsReadOnly = true;

			builder.RegisterInstance(textFiles);
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		// Act
		sut.Load(tab);

		// Assert
		tab.IsReadOnly
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="NotepadTexts.Load" />: a change of the text puts its write off until typing pauses.
	/// </summary>
	[Test]
	public void Load_Puts_The_Write_Off_Until_Typing_Pauses()
	{
		// Arrange
		using Subject<Unit> changes = new();

		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		ITypingPause typingPause = Substitute.For<ITypingPause>();

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			DocumentCodec codec = new();

			IDocumentText document = Substitute.For<IDocumentText>();

			IEncodedDocument editor = Substitute.For<IEncodedDocument>();

			ITypingPauseFactory typingPauseFactory = Substitute.For<ITypingPauseFactory>();

			document
				.Changed
				.Returns(changes);

			editor
				.Codec
				.Returns(codec);

			editor
				.Document
				.Returns(document);

			textFiles
				.Read("notes.txt")
				.Returns(Encoding.UTF8.GetBytes("Text"));

			tab
				.Editor
				.Returns(editor);

			tab
				.FileName
				.Returns("notes.txt");

			typingPauseFactory
				.Create(Arg.Any<Action>())
				.Returns(typingPause);

			builder.RegisterInstance(textFiles);

			builder.RegisterInstance(typingPauseFactory);
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		sut.Load(tab);

		// Act
		changes.OnNext(Unit.Default);

		// Assert
		typingPause
			.Received(1)
			.Restart();

		textFiles
			.DidNotReceive()
			.Write(Arg.Any<string>(), Arg.Any<byte[]>());
	}

	/// <summary>
	/// <see cref="NotepadTexts.Load" />: bytes that are not text in any encoding are read in ISO-8859-1, which reads every
	/// byte, so the file stays the user's to read and edit.
	/// </summary>
	[Test]
	public void Load_Reads_Bytes_That_Are_Not_Text_In_Latin1()
	{
		// Arrange
		DocumentCodec codec = new();

		IEncodedDocument editor = Substitute.For<IEncodedDocument>();

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDocumentText document = Substitute.For<IDocumentText>();

			INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

			// An unstubbed observable gives a value at once, which would be a change of the text.
			document
				.Changed
				.Returns(Observable.Never<Unit>());

			editor
				.Codec
				.Returns(codec);

			editor
				.Document
				.Returns(document);

			// A zero byte with an odd count of bytes, so neither UTF-16 nor any code page takes them for text.
			textFiles
				.Read("notes.txt")
				.Returns([0x00, 0xFF, 0x00]);

			tab
				.Editor
				.Returns(editor);

			tab
				.FileName
				.Returns("notes.txt");

			builder.RegisterInstance(textFiles);
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		// Act
		sut.Load(tab);

		// Assert
		editor
			.Received(1)
			.ReplaceText("\0\u00FF\0");

		codec.Encoding
			.Should()
			.Be(Encoding.Latin1.WebName);

		tab.IsReadOnly
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="NotepadTexts.Load" />: the text is read in the encoding of the tab.
	/// </summary>
	[Test]
	public void Load_Reads_The_Text_In_The_Encoding_Of_The_Tab()
	{
		// Arrange
		IEncodedDocument editor = Substitute.For<IEncodedDocument>();

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			Encoding koi8 = CodePagesEncodingProvider
				.Instance
				.GetEncoding("koi8-r")!;

			DocumentCodec codec = new();

			// The settings keep KOI8-R for the tab, which no system takes for the bytes of a file.
			codec.Read([], koi8.WebName);

			IDocumentText document = Substitute.For<IDocumentText>();

			INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

			// An unstubbed observable gives a value at once, which would be a change of the text.
			document
				.Changed
				.Returns(Observable.Never<Unit>());

			editor
				.Codec
				.Returns(codec);

			editor
				.Document
				.Returns(document);

			textFiles
				.Read("notes.txt")
				.Returns(koi8.GetBytes("Привет"));

			tab
				.Editor
				.Returns(editor);

			tab
				.FileName
				.Returns("notes.txt");

			builder.RegisterInstance(textFiles);
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		// Act
		sut.Load(tab);

		// Assert
		editor
			.Received(1)
			.ReplaceText("Привет");
	}

	/// <summary>
	/// <see cref="NotepadTexts.Load" />: a text that its encoding cannot hold switches to UTF-8 before it is written, so
	/// the settings name UTF-8 first.
	/// </summary>
	[Test]
	public void Load_Refreshes_The_Encoding_Before_Writing_A_Text_In_Utf8()
	{
		// Arrange
		using Subject<Unit> changes = new();

		Action? write = null;

		IEncodedDocument editor = Substitute.For<IEncodedDocument>();

		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			byte[] contents = [.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes("Text")];

			DocumentCodec codec = new();

			IDocumentText document = Substitute.For<IDocumentText>();

			ITypingPauseFactory typingPauseFactory = Substitute.For<ITypingPauseFactory>();

			document
				.Changed
				.Returns(changes);

			// A lone surrogate, which UTF-16 cannot hold either.
			document
				.Text
				.Returns("Text\uD800");

			editor
				.Codec
				.Returns(codec);

			editor
				.Document
				.Returns(document);

			textFiles
				.Read("notes.txt")
				.Returns(contents);

			tab
				.Editor
				.Returns(editor);

			tab
				.FileName
				.Returns("notes.txt");

			typingPauseFactory
				.Create(Arg.Do<Action>(x => write = x))
				.Returns(Substitute.For<ITypingPause>());

			builder.RegisterInstance(textFiles);

			builder.RegisterInstance(typingPauseFactory);
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		sut.Load(tab);

		changes.OnNext(Unit.Default);

		// Act
		write!();

		// Assert
		Received.InOrder(() =>
		{
			editor.RefreshEncoding();

			textFiles.Write("notes.txt", Arg.Any<byte[]>());
		});
	}

	/// <summary>
	/// <see cref="NotepadTexts.Load" />: a file read under another name than the one its tab shows, here with white
	/// space at an edge, takes the name of the tab with the first written text, which goes into it.
	/// </summary>
	[Test]
	public void Load_Renames_The_File_After_Its_Tab_With_The_First_Write()
	{
		// Arrange
		using Subject<Unit> changes = new();

		Action? write = null;

		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			DocumentCodec codec = new();

			IDocumentText document = Substitute.For<IDocumentText>();

			IEncodedDocument editor = Substitute.For<IEncodedDocument>();

			ITypingPauseFactory typingPauseFactory = Substitute.For<ITypingPauseFactory>();

			document
				.Changed
				.Returns(changes);

			document
				.Text
				.Returns("Changed");

			editor
				.Codec
				.Returns(codec);

			editor
				.Document
				.Returns(document);

			textFiles
				.Rename(" notes.txt", "notes.txt")
				.Returns(true);

			textFiles
				.Read(" notes.txt")
				.Returns(Encoding.UTF8.GetBytes("Text"));

			tab
				.Editor
				.Returns(editor);

			tab.FileName = " notes.txt";

			tab.Name = "notes";

			typingPauseFactory
				.Create(Arg.Do<Action>(x => write = x))
				.Returns(Substitute.For<ITypingPause>());

			builder.RegisterInstance(textFiles);

			builder.RegisterInstance(typingPauseFactory);

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		sut.Load(tab);

		changes.OnNext(Unit.Default);

		// Act
		write!();

		// Assert
		tab.FileName
			.Should()
			.Be("notes.txt");

		textFiles
			.Received(1)
			.Write("notes.txt", Arg.Any<byte[]>());
	}

	/// <summary>
	/// <see cref="NotepadTexts.Load" />: a text that its encoding cannot hold is written in UTF-8, where a lone surrogate
	/// becomes the replacement character.
	/// </summary>
	[Test]
	public void Load_Writes_A_Text_That_Its_Encoding_Cannot_Hold_In_Utf8()
	{
		// Arrange
		using Subject<Unit> changes = new();

		Action? write = null;

		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			byte[] contents = [.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes("Text")];

			DocumentCodec codec = new();

			IDocumentText document = Substitute.For<IDocumentText>();

			IEncodedDocument editor = Substitute.For<IEncodedDocument>();

			ITypingPauseFactory typingPauseFactory = Substitute.For<ITypingPauseFactory>();

			document
				.Changed
				.Returns(changes);

			// A lone surrogate, which UTF-16 cannot hold either.
			document
				.Text
				.Returns("Text\uD800");

			editor
				.Codec
				.Returns(codec);

			editor
				.Document
				.Returns(document);

			textFiles
				.Read("notes.txt")
				.Returns(contents);

			tab
				.Editor
				.Returns(editor);

			tab
				.FileName
				.Returns("notes.txt");

			typingPauseFactory
				.Create(Arg.Do<Action>(x => write = x))
				.Returns(Substitute.For<ITypingPause>());

			builder.RegisterInstance(textFiles);

			builder.RegisterInstance(typingPauseFactory);
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		sut.Load(tab);

		changes.OnNext(Unit.Default);

		// Act
		write!();

		// Assert
		textFiles.Received(1).Write(
			"notes.txt",
			Arg.Is<byte[]>(x => x.SequenceEqual(Encoding.UTF8.GetBytes("Text�"))));
	}

	/// <summary>
	/// <see cref="NotepadTexts.Load" />: bytes that are not text, read in ISO-8859-1, go back to the disk as they were.
	/// </summary>
	[Test]
	public void Load_Writes_Bytes_That_Are_Not_Text_Back_The_Same()
	{
		// Arrange
		using Subject<Unit> changes = new();

		Action? write = null;

		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			DocumentCodec codec = new();

			IDocumentText document = Substitute.For<IDocumentText>();

			IEncodedDocument editor = Substitute.For<IEncodedDocument>();

			ITypingPauseFactory typingPauseFactory = Substitute.For<ITypingPauseFactory>();

			document
				.Changed
				.Returns(changes);

			// The text as read, every byte a character of its own.
			document
				.Text
				.Returns("\0\u0081\u00FF");

			editor
				.Codec
				.Returns(codec);

			editor
				.Document
				.Returns(document);

			// A zero byte with an odd count of bytes, so neither UTF-16 nor any code page takes them for text.
			textFiles
				.Read("notes.txt")
				.Returns([0x00, 0x81, 0xFF]);

			tab
				.Editor
				.Returns(editor);

			tab
				.FileName
				.Returns("notes.txt");

			typingPauseFactory
				.Create(Arg.Do<Action>(x => write = x))
				.Returns(Substitute.For<ITypingPause>());

			builder.RegisterInstance(textFiles);

			builder.RegisterInstance(typingPauseFactory);
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		sut.Load(tab);

		changes.OnNext(Unit.Default);

		// Act
		write!();

		// Assert
		textFiles
			.Received(1)
			.Write("notes.txt", Arg.Is<byte[]>(x => x.SequenceEqual(new byte[] { 0x00, 0x81, 0xFF })));
	}

	/// <summary>
	/// <see cref="NotepadTexts.Load" />: a changed text is written in its encoding once typing pauses.
	/// </summary>
	[Test]
	public void Load_Writes_The_Changed_Text_When_Typing_Pauses()
	{
		// Arrange
		byte[] expected = [.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes("Changed")];

		using Subject<Unit> changes = new();

		Action? write = null;

		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			byte[] contents = [.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes("Text")];

			DocumentCodec codec = new();

			IDocumentText document = Substitute.For<IDocumentText>();

			IEncodedDocument editor = Substitute.For<IEncodedDocument>();

			ITypingPauseFactory typingPauseFactory = Substitute.For<ITypingPauseFactory>();

			document
				.Changed
				.Returns(changes);

			document
				.Text
				.Returns("Changed");

			editor
				.Codec
				.Returns(codec);

			editor
				.Document
				.Returns(document);

			textFiles
				.Read("notes.txt")
				.Returns(contents);

			tab
				.Editor
				.Returns(editor);

			tab
				.FileName
				.Returns("notes.txt");

			typingPauseFactory
				.Create(Arg.Do<Action>(x => write = x))
				.Returns(Substitute.For<ITypingPause>());

			builder.RegisterInstance(textFiles);

			builder.RegisterInstance(typingPauseFactory);
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		sut.Load(tab);

		changes.OnNext(Unit.Default);

		// Act
		write!();

		// Assert
		textFiles.Received(1).Write(
			"notes.txt",
			Arg.Is<byte[]>(x => x.SequenceEqual(expected)));
	}

	/// <summary>
	/// <see cref="NotepadTexts.Load" />: a file that cannot be renamed takes the text under its old name, and the
	/// next write tries the rename again.
	/// </summary>
	[Test]
	public void Load_Writes_Under_The_Old_Name_Until_The_File_Can_Be_Renamed()
	{
		// Arrange
		using Subject<Unit> changes = new();

		Action? write = null;

		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			DocumentCodec codec = new();

			IDocumentText document = Substitute.For<IDocumentText>();

			IEncodedDocument editor = Substitute.For<IEncodedDocument>();

			ITypingPauseFactory typingPauseFactory = Substitute.For<ITypingPauseFactory>();

			document
				.Changed
				.Returns(changes);

			document
				.Text
				.Returns("Changed");

			editor
				.Codec
				.Returns(codec);

			editor
				.Document
				.Returns(document);

			// The first rename fails, the second one succeeds.
			textFiles
				.Rename(" notes.txt", "notes.txt")
				.Returns(false, true);

			textFiles
				.Read(" notes.txt")
				.Returns(Encoding.UTF8.GetBytes("Text"));

			tab
				.Editor
				.Returns(editor);

			tab.FileName = " notes.txt";

			tab.Name = "notes";

			typingPauseFactory
				.Create(Arg.Do<Action>(x => write = x))
				.Returns(Substitute.For<ITypingPause>());

			builder.RegisterInstance(textFiles);

			builder.RegisterInstance(typingPauseFactory);

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		sut.Load(tab);

		changes.OnNext(Unit.Default);

		write!();

		// Act
		write!();

		// Assert
		textFiles
			.Received(1)
			.Write(" notes.txt", Arg.Any<byte[]>());

		textFiles
			.Received(1)
			.Write("notes.txt", Arg.Any<byte[]>());

		tab.FileName
			.Should()
			.Be("notes.txt");
	}

	/// <summary>
	/// <see cref="NotepadTexts.Rename" />: the file of the text takes the new name, and the tab follows it.
	/// </summary>
	[Test]
	public void Rename_Gives_The_Tab_And_Its_File_The_New_Name()
	{
		// Arrange
		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			textFiles
				.Rename("notes.txt", "plan.txt")
				.Returns(true);

			tab
				.FileName
				.Returns("notes.txt");

			builder.RegisterInstance(textFiles);

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		// Act
		sut.Rename(tab, "plan");

		// Assert
		textFiles
			.Received(1)
			.Rename("notes.txt", "plan.txt");

		tab
			.Received(1)
			.FileName = "plan.txt";

		tab
			.Received(1)
			.Name = "plan";
	}

	/// <summary>
	/// <see cref="NotepadTexts.Rename" />: a file that cannot be renamed keeps the tab as it was, and the user is told.
	/// </summary>
	[Test]
	public void Rename_Keeps_The_Name_When_The_File_Cannot_Be_Renamed()
	{
		// Arrange
		INotificationService notification = Substitute.For<INotificationService>();

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

			// The scenario: the file is not renamed.
			textFiles
				.Rename("notes.txt", "plan.txt")
				.Returns(false);

			tab
				.FileName
				.Returns("notes.txt");

			builder.RegisterInstance(notification);

			builder.RegisterInstance(textFiles);

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		// Act
		sut.Rename(tab, "plan");

		// Assert
		tab
			.DidNotReceive()
			.FileName = Arg.Any<string>();

		tab
			.DidNotReceive()
			.Name = Arg.Any<string>();

		notification
			.Received(1)
			.ShowErrorSnackbar(Arg.Any<string>(), SnackbarHostIdentifiers.Notepad);
	}

	/// <summary>
	/// <see cref="NotepadTexts.Rename" />: a name whose file is the file of the tab already leaves the file alone.
	/// </summary>
	[Test]
	public void Rename_Leaves_The_File_Alone_When_Its_Name_Stays()
	{
		// Arrange
		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			tab
				.FileName
				.Returns("notes.txt");

			builder.RegisterInstance(textFiles);

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		// Act
		sut.Rename(tab, "notes");

		// Assert
		textFiles
			.DidNotReceive()
			.Rename(Arg.Any<string>(), Arg.Any<string>());

		tab
			.Received(1)
			.Name = "notes";
	}

	/// <summary>
	/// <see cref="NotepadTexts.WritePending" />: a text already written once typing paused is not written again.
	/// </summary>
	[Test]
	public void WritePending_Leaves_A_Text_Written_After_Its_Pause()
	{
		// Arrange
		using Subject<Unit> changes = new();

		FakeTimeProvider time = new();

		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDocumentText document = Substitute.For<IDocumentText>();

			IEncodedDocument editor = Substitute.For<IEncodedDocument>();

			document
				.Changed
				.Returns(changes);

			document
				.Text
				.Returns("Changed");

			editor
				.Codec
				.Returns(new DocumentCodec());

			editor
				.Document
				.Returns(document);

			tab
				.Editor
				.Returns(editor);

			tab
				.FileName
				.Returns("notes.txt");

			textFiles
				.Read("notes.txt")
				.Returns(Encoding.UTF8.GetBytes("Text"));

			builder.RegisterInstance(textFiles);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<TypingPauseFactory>()
				.As<ITypingPauseFactory>();
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		sut.Load(tab);

		changes.OnNext(Unit.Default);

		time.Advance(TypingPause.Delay);

		// Act
		sut.WritePending();

		// Assert
		textFiles
			.Received(1)
			.Write("notes.txt", Arg.Any<byte[]>());
	}

	/// <summary>
	/// <see cref="NotepadTexts.WritePending" />: a text written at once is not written again when its
	/// pause would have ended.
	/// </summary>
	[Test]
	public void WritePending_Writes_A_Waiting_Text_Once()
	{
		// Arrange
		using Subject<Unit> changes = new();

		FakeTimeProvider time = new();

		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		INotepadTab tab = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDocumentText document = Substitute.For<IDocumentText>();

			IEncodedDocument editor = Substitute.For<IEncodedDocument>();

			document
				.Changed
				.Returns(changes);

			document
				.Text
				.Returns("Changed");

			editor
				.Codec
				.Returns(new DocumentCodec());

			editor
				.Document
				.Returns(document);

			tab
				.Editor
				.Returns(editor);

			tab
				.FileName
				.Returns("notes.txt");

			textFiles
				.Read("notes.txt")
				.Returns(Encoding.UTF8.GetBytes("Text"));

			builder.RegisterInstance(textFiles);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<TypingPauseFactory>()
				.As<ITypingPauseFactory>();
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		sut.Load(tab);

		changes.OnNext(Unit.Default);

		// Act
		sut.WritePending();

		time.Advance(TypingPause.Delay);

		// Assert
		textFiles
			.Received(1)
			.Write("notes.txt", Arg.Any<byte[]>());
	}

	/// <summary>
	/// <see cref="NotepadTexts.WritePending" />: the texts that still wait for a pause in typing are written at once.
	/// </summary>
	[Test]
	public void WritePending_Writes_The_Texts_Waiting_For_A_Pause()
	{
		// Arrange
		using Subject<Unit> changes = new();

		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		INotepadTab notes = Substitute.For<INotepadTab>();

		INotepadTab plan = Substitute.For<INotepadTab>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDocumentText document = Substitute.For<IDocumentText>();

			IEncodedDocument editor = Substitute.For<IEncodedDocument>();

			document
				.Changed
				.Returns(changes);

			document
				.Text
				.Returns("Changed");

			editor
				.Codec
				.Returns(new DocumentCodec());

			editor
				.Document
				.Returns(document);

			notes
				.Editor
				.Returns(editor);

			notes
				.FileName
				.Returns("notes.txt");

			plan
				.Editor
				.Returns(editor);

			plan
				.FileName
				.Returns("plan.txt");

			textFiles
				.Read("notes.txt")
				.Returns(Encoding.UTF8.GetBytes("Text"));

			textFiles
				.Read("plan.txt")
				.Returns(Encoding.UTF8.GetBytes("Text"));

			builder.RegisterInstance(textFiles);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			// The pause starts a timer, which the fake of the container has none of.
			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();

			builder
				.RegisterType<TypingPauseFactory>()
				.As<ITypingPauseFactory>();
		});

		NotepadTexts sut = mock.Create<NotepadTexts>();

		sut.Load(notes);

		sut.Load(plan);

		changes.OnNext(Unit.Default);

		// Act
		sut.WritePending();

		// Assert
		textFiles
			.Received(1)
			.Write("notes.txt", Arg.Any<byte[]>());

		textFiles
			.Received(1)
			.Write("plan.txt", Arg.Any<byte[]>());
	}
	#endregion
}
