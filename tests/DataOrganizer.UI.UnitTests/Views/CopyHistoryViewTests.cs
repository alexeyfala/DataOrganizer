using Autofac;
using Autofac.Extras.Moq;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Database.Repository.Interfaces.Database;
using DataOrganizer.Documents.Editor.Messages;
using DataOrganizer.Documents.FileContents.Enums;
using DataOrganizer.Documents.FileContents.Interfaces;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Services;
using DataOrganizer.UI.Behaviors.Input;
using DataOrganizer.UI.Controls;
using DataOrganizer.UI.UnitTests.TestHelpers;
using DataOrganizer.UI.ViewModels;
using DataOrganizer.UI.Views;
using DataOrganizer.Workflows.AppLifecycle.Services;
using Material.Icons.Avalonia;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.UI.UnitTests.Views;

/// <summary>
/// Tests of <see cref="CopyHistoryView" /> type.
/// </summary>
[TestFixture]
internal sealed class CopyHistoryViewTests
{
	#region Data
	/// <summary>
	/// Time longer than the pause of the pointer before the tip of a file shows.
	/// </summary>
	private static readonly TimeSpan PastTheTipDelay = TimeSpan.FromSeconds(1.0);
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="FileListViewModelBase.CopyContentCommand" />: a click on the copy button of a file in the list copies the
	/// text of the file.
	/// </summary>
	[AvaloniaTest]
	public async Task Click_On_The_Copy_Button_Copies_The_Text_Of_The_File()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		IFileTextCopier fileTextCopier = Substitute.For<IFileTextCopier>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ICopyHistory copyHistory = Substitute.For<ICopyHistory>();

			WorkSession session = new();

			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			dbAccess
				.ExistsAsync(file.Id, Arg.Any<CancellationToken>())
				.Returns(true);

			fileTextCopier
				.CopyAsync(file, Arg.Any<string>(), Arg.Any<CancellationToken>())
				.Returns(FileTextStatus.Text);

			copyHistory
				.ItemIds
				.Returns(new ReadOnlyObservableCollection<Guid>([file.Id]));

			session
				.Hierarchy
				.Add(file);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance(fileTextCopier);

			builder.RegisterInstance(copyHistory);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();

			builder
				.RegisterType<ContentCopier>()
				.As<IContentCopier>();
		});

		CopyHistoryViewModel viewModel = mock.Create<CopyHistoryViewModel>();

		CopyHistoryView view = new()
		{
			DataContext = viewModel
		};

		Window window = new()
		{
			Content = view,
			Height = 300.0,
			Width = 400.0
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		Button button = FindCopyButton(window, viewModel, file);

		// Act
		window.Click(button);

		await Dispatcher
			.UIThread
			.RunJobsUntilAsync(() => fileTextCopier.ReceivedCalls().Any());

		window.Close();

		// Assert
		await fileTextCopier
			.Received(1)
			.CopyAsync(file, Arg.Any<string>(), Arg.Any<CancellationToken>());
	}

	/// <summary>
	/// <see cref="FileListViewModelBase.CopyContentCommand" />: a click on the copy button of a file in the list highlights
	/// the file there.
	/// </summary>
	[AvaloniaTest]
	public async Task Click_On_The_Copy_Button_Highlights_The_File()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ICopyHistory copyHistory = Substitute.For<ICopyHistory>();

			WorkSession session = new();

			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			IFileTextCopier fileTextCopier = Substitute.For<IFileTextCopier>();

			dbAccess
				.ExistsAsync(file.Id, Arg.Any<CancellationToken>())
				.Returns(true);

			fileTextCopier
				.CopyAsync(file, Arg.Any<string>(), Arg.Any<CancellationToken>())
				.Returns(FileTextStatus.Text);

			copyHistory
				.ItemIds
				.Returns(new ReadOnlyObservableCollection<Guid>([file.Id]));

			session
				.Hierarchy
				.Add(file);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance(fileTextCopier);

			builder.RegisterInstance(copyHistory);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();

			builder
				.RegisterType<ContentCopier>()
				.As<IContentCopier>();
		});

		CopyHistoryViewModel viewModel = mock.Create<CopyHistoryViewModel>();

		CopyHistoryView view = new()
		{
			DataContext = viewModel
		};

		Window window = new()
		{
			Content = view,
			Height = 300.0,
			Width = 400.0
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		ListBoxItem item = window
			.GetVisualDescendants()
			.OfType<ListBoxItem>()
			.First(x => x.DataContext == file);

		IBrush? background = item.Background;

		Button button = FindCopyButton(window, viewModel, file);

		// Act
		window.Click(button);

		await Dispatcher
			.UIThread
			.RunJobsUntilAsync(() => !ReferenceEquals(item.Background, background));

		IBrush? highlight = item.Background;

		window.Close();

		// Assert
		highlight
			.Should()
			.NotBeSameAs(background);
	}

	/// <summary>
	/// <see cref="FileListViewModelBase.CopyContentCommand" />: a click on the copy button of a file in the list selects the
	/// file.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_The_Copy_Button_Selects_The_File()
	{
		// Arrange
		FileDto[] files = [.. ItemDtoFactory.CreateFileDtos(2)];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ICopyHistory copyHistory = Substitute.For<ICopyHistory>();

			WorkSession session = new();

			copyHistory
				.ItemIds
				.Returns(new ReadOnlyObservableCollection<Guid>([.. files.Select(x => x.Id)]));

			copyHistory
				.SelectedItemId
				.Returns(files[0].Id);

			session
				.Hierarchy
				.AddRange(files);

			builder.RegisterInstance(copyHistory);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		CopyHistoryViewModel viewModel = mock.Create<CopyHistoryViewModel>();

		CopyHistoryView view = new()
		{
			DataContext = viewModel
		};

		Window window = new()
		{
			Content = view,
			Height = 300.0,
			Width = 400.0
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		Button button = FindCopyButton(window, viewModel, files[1]);

		// Act
		window.Click(button);

		Dispatcher
			.UIThread
			.RunJobs();

		window.Close();

		// Assert
		viewModel.SelectedItem
			.Should()
			.BeSameAs(files[1]);
	}

	/// <summary>
	/// <see cref="FileListViewModelBase.CopyContentCommand" />: the copy button of a file open in the editor is disabled.
	/// </summary>
	[AvaloniaTest]
	public void Copy_Button_Of_An_Opened_File_Is_Disabled()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto(isEditing: true);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ICopyHistory copyHistory = Substitute.For<ICopyHistory>();

			WorkSession session = new();

			copyHistory
				.ItemIds
				.Returns(new ReadOnlyObservableCollection<Guid>([file.Id]));

			session
				.Hierarchy
				.Add(file);

			builder.RegisterInstance(copyHistory);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		CopyHistoryViewModel viewModel = mock.Create<CopyHistoryViewModel>();

		CopyHistoryView view = new()
		{
			DataContext = viewModel
		};

		Window window = new()
		{
			Content = view,
			Height = 300.0,
			Width = 400.0
		};

		// Act
		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		bool isEnabled = FindCopyButton(window, viewModel, file).IsEffectivelyEnabled;

		window.Close();

		// Assert
		isEnabled
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="CopyHistoryView" />: an input inside the open note of a file in the list opens no menu of the file, leaves
	/// it unselected and does not show it in the editor, while the menu of the note text opens where it belongs.
	/// </summary>
	[AvaloniaTest]
	[TestCaseSource(typeof(NoteInputCases), nameof(NoteInputCases.All))]
	[NoteHost(typeof(CopyHistoryView))]
	public void NoteInput_Leaves_A_File_Row_Alone(NoteInput input, int textMenuOpenings)
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto(note: [1]);

		List<ShowInEditorMessage> shown = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ICopyHistory copyHistory = Substitute.For<ICopyHistory>();

			WorkSession session = new();

			StrongReferenceMessenger messenger = new();

			copyHistory
				.ItemIds
				.Returns(new ReadOnlyObservableCollection<Guid>([file.Id]));

			session
				.Hierarchy
				.Add(file);

			messenger.Register<List<ShowInEditorMessage>, ShowInEditorMessage>(
				shown,
				static (recipient, message) => recipient.Add(message));

			builder.RegisterInstance(copyHistory);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();

			builder.RegisterInstance<IMessenger>(messenger);
		});

		CopyHistoryViewModel viewModel = mock.Create<CopyHistoryViewModel>();

		CopyHistoryView view = new()
		{
			DataContext = viewModel
		};

		Window window = HeadlessWindow.Show(view);

		Grid row = window
			.GetVisualDescendants()
			.OfType<Grid>()
			.First(x => x.DataContext == file && x.ContextFlyout is LazyMenuFlyout);

		NoteView note = row
			.GetVisualDescendants()
			.OfType<NoteView>()
			.Single();

		// The markup resolves the reader of notes from the services of the running application, which a test has not.
		note.Note = "Note";

		note.OpenNote();

		// Act
		int openings = note.Give(input);

		bool isFileMenuOpen = row.ContextFlyout!.IsOpen;

		bool isTextMenuOpen = note.GetNoteText().ContextFlyout!.IsOpen;

		FileDto? selected = viewModel.SelectedItem;

		window.Close();

		// Assert
		isFileMenuOpen
			.Should()
			.BeFalse();

		isTextMenuOpen
			.Should()
			.Be(textMenuOpenings > 0);

		openings
			.Should()
			.Be(textMenuOpenings);

		selected
			.Should()
			.BeNull();

		shown
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="FilePreviewToolTipBehavior" />: the pointer resting on the eye icon of a file shows the start of its
	/// text in a tip.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_On_The_Eye_Icon_Shows_The_Preview_Of_The_File()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		FakeTimeProvider time = new();

		IFilePreviewReader reader = Substitute.For<IFilePreviewReader>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ICopyHistory copyHistory = Substitute.For<ICopyHistory>();

			WorkSession session = new();

			reader
				.ReadPreviewAsync(file)
				.Returns("Hi");

			copyHistory
				.ItemIds
				.Returns(new ReadOnlyObservableCollection<Guid>([file.Id]));

			session
				.Hierarchy
				.Add(file);

			builder.RegisterInstance(copyHistory);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		CopyHistoryViewModel viewModel = mock.Create<CopyHistoryViewModel>();

		CopyHistoryView view = new()
		{
			DataContext = viewModel
		};

		Window window = new()
		{
			Content = view,
			Height = 300.0,
			Width = 400.0
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		MaterialIcon icon = window
			.GetVisualDescendants()
			.OfType<MaterialIcon>()
			.First(x => x.DataContext == file && Interaction.GetBehaviors(x).OfType<FilePreviewToolTipBehavior>().Any());

		FilePreviewToolTipBehavior behavior = Interaction
			.GetBehaviors(icon)
			.OfType<FilePreviewToolTipBehavior>()
			.Single();

		// The markup resolves the reader from the services of the running application, which a test has not.
		behavior.Reader = reader;

		behavior.RunOnce = (action, delay) => time.CreateTimer(_ => action(), null, delay, Timeout.InfiniteTimeSpan);

		// Act
		window.MouseMove(window.CenterOf(icon));

		time.RunJobsFor(PastTheTipDelay);

		object? tip = ToolTip.GetTip(icon);

		ToolTip.SetIsOpen(icon, false);

		window.Close();

		// Assert
		tip
			.Should()
			.Be("Hi");
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the copy button of a file in the list.
	/// </summary>
	private static Button FindCopyButton(Window window, FileListViewModelBase viewModel, FileDto file)
	{
		return window
			.GetVisualDescendants()
			.OfType<Button>()
			.First(x => x.DataContext == file && x.Command == viewModel.CopyContentCommand);
	}
	#endregion
}
