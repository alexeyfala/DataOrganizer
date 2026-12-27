using Autofac;
using Autofac.Extras.Moq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AvaloniaEdit.Document;
using AwesomeAssertions;
using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.TestSupport.Common;
using DataOrganizer.UI.Controls;
using DataOrganizer.UI.Interfaces.Views;
using DataOrganizer.UI.UnitTests.TestHelpers;
using DataOrganizer.UI.ViewModels;
using DataOrganizer.UI.Views;
using DataOrganizer.Workflows.AppLifecycle.Services;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace DataOrganizer.UI.UnitTests.Views;

/// <summary>
/// Tests of <see cref="EditingFilesView" /> type.
/// </summary>
[TestFixture]
internal sealed class EditingFilesViewTests
{
	#region Data
	/// <summary>
	/// Time longer than the pause before the first focus of a text.
	/// </summary>
	private static readonly TimeSpan PastThePause = TimeSpan.FromSeconds(1.0);
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="EditingFilesViewModel.CloseTabFromOutside" />: after such a close, a click on another tab and Ctrl+Tab back
	/// to the tab in place of the closed one give the focus to their texts.
	/// </summary>
	[AvaloniaTest]
	public void Click_And_CtrlTab_After_A_Close_From_Outside_Give_The_Focus_To_The_Texts()
	{
		// Arrange
		FakeTimeProvider time = new();

		FileDto[] files = [.. ItemDtoFactory.CreateFileDtos(count: 3)];

		Dictionary<FileDto, DocumentEditorView> editors = files.ToDictionary(static x => x, _ => new DocumentEditorView
		{
			Document = new TextDocument(),
			RunOnce = (action, delay) => time.CreateTimer(_ => action(), null, delay, Timeout.InfiniteTimeSpan)
		});

		using AutoMock mock = AutoMock.GetLoose();

		EditingFilesViewModel viewModel = mock.Create<EditingFilesViewModel>();

		files.ForEach(viewModel.OpenInEditor);

		viewModel.SelectedIndex = 0;

		Window window = new()
		{
			Content = new EditingFilesView
			{
				DataContext = viewModel
			},
			Height = 600.0,
			Width = 800.0
		};

		// The application keeps the template among its own, which the tests do without.
		window
			.DataTemplates
			.Add(new FuncDataTemplate<FileDto>((x, _) => editors[x]));

		window.Show();

		time.RunJobsFor(PastThePause);

		viewModel.CloseTabFromOutside(files[0]);

		time.RunJobsFor(PastThePause);

		DocumentTabControl tabs = window
			.GetVisualDescendants()
			.OfType<DocumentTabControl>()
			.Single();

		Point point = window.CenterOf(tabs.GetHeaderText(files[2].Name));

		// Act
		window.Click(point);

		time.RunJobsFor(PastThePause);

		window.KeyTextInput("clicked");

		window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.Control);

		window.KeyReleaseQwerty(PhysicalKey.Tab, RawInputModifiers.Control);

		Dispatcher
			.UIThread
			.RunJobs();

		window.KeyTextInput("switched");

		// Assert
		editors[files[2]].Document!.Text
			.Should()
			.Be("clicked");

		editors[files[1]].Document!.Text
			.Should()
			.Be("switched");
	}

	/// <summary>
	/// <see cref="EditingFilesViewModel.CloseTabCommand" />: after a tab has closed from outside, the close button of a tab
	/// gives the focus to the text of the tab in its place.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_The_Close_Button_After_A_Close_From_Outside_Gives_The_Focus_To_The_Next_Text()
	{
		// Arrange
		FakeTimeProvider time = new();

		FileDto[] files = [.. ItemDtoFactory.CreateFileDtos(count: 3)];

		Dictionary<FileDto, DocumentEditorView> editors = files.ToDictionary(static x => x, _ => new DocumentEditorView
		{
			Document = new TextDocument(),
			RunOnce = (action, delay) => time.CreateTimer(_ => action(), null, delay, Timeout.InfiniteTimeSpan)
		});

		using AutoMock mock = AutoMock.GetLoose();

		EditingFilesViewModel viewModel = mock.Create<EditingFilesViewModel>();

		files.ForEach(viewModel.OpenInEditor);

		viewModel.SelectedIndex = 0;

		Window window = new()
		{
			Content = new EditingFilesView
			{
				DataContext = viewModel
			},
			Height = 600.0,
			Width = 800.0
		};

		// The application keeps the template among its own, which the tests do without.
		window
			.DataTemplates
			.Add(new FuncDataTemplate<FileDto>((x, _) => editors[x]));

		window.Show();

		time.RunJobsFor(PastThePause);

		viewModel.CloseTabFromOutside(files[0]);

		time.RunJobsFor(PastThePause);

		Button closeButton = window
			.GetVisualDescendants()
			.OfType<DocumentTabControl>()
			.Single()
			.GetCloseButton(0);

		Point point = window.CenterOf(closeButton);

		// Act
		window.Click(point);

		time.RunJobsFor(PastThePause);

		window.KeyTextInput("typed");

		// Assert
		editors[files[2]].Document!.Text
			.Should()
			.Be("typed");
	}

	/// <summary>
	/// <see cref="EditingFilesViewModel.CloseTabCommand" />: the close button of a tab closes its file.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_The_Close_Button_Closes_The_File()
	{
		// Arrange
		// A kind with no editor keeps the content of the tab light.
		FileDto dto = ItemDtoFactory.CreateFileDto(kind: EntityKind.Folder);

		using AutoMock mock = AutoMock.GetLoose();

		EditingFilesViewModel viewModel = mock.Create<EditingFilesViewModel>();

		viewModel.OpenInEditor(dto);

		Window window = new()
		{
			Content = new EditingFilesView
			{
				DataContext = viewModel
			},
			Height = 600.0,
			Width = 800.0
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		Button closeButton = window
			.GetVisualDescendants()
			.OfType<DocumentTabControl>()
			.Single()
			.ContainerFromIndex(0)!
			.GetVisualDescendants()
			.OfType<Button>()
			.Single();

		Point point = window.CenterOf(closeButton);

		// Act
		window.Click(point);

		// Assert
		viewModel.Items
			.Should()
			.NotContain(dto);
	}

	/// <summary>
	/// <see cref="EditingFilesViewModel.CloseTabCommand" />: the view of a closed file leaves the cache once another tab
	/// has taken the place of its tab.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_The_Close_Button_Forgets_The_View_Once_Another_Tab_Is_Selected()
	{
		// Arrange
		FileDto[] files = [.. ItemDtoFactory.CreateFileDtos(count: 2)];

		IDataTemplate template = Substitute.For<IDataTemplate, IViewCache>();

		template
			.Match(Arg.Any<object?>())
			.Returns(x => x.Arg<object?>() is FileDto);

		template
			.Build(Arg.Any<object?>())
			.Returns(_ => new Border());

		using AutoMock mock = AutoMock.GetLoose();

		EditingFilesViewModel viewModel = mock.Create<EditingFilesViewModel>();

		viewModel.OpenInEditor(files[0]);

		viewModel.OpenInEditor(files[1]);

		viewModel.SelectedIndex = 0;

		Window window = new()
		{
			Content = new EditingFilesView
			{
				DataContext = viewModel
			},
			Height = 600.0,
			Width = 800.0
		};

		// The application keeps the template among its own, which the tests do without.
		window
			.DataTemplates
			.Add(template);

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		DocumentTabControl tabs = window
			.GetVisualDescendants()
			.OfType<DocumentTabControl>()
			.Single();

		object? selected = null;

		((IViewCache)template)
			.When(x => x.Remove(files[0]))
			.Do(_ => selected = tabs.SelectedItem);

		Button closeButton = tabs
			.ContainerFromIndex(0)!
			.GetVisualDescendants()
			.OfType<Button>()
			.Single();

		Point point = window.CenterOf(closeButton);

		// Act
		window.Click(point);

		// Assert
		selected
			.Should()
			.BeSameAs(files[1]);
	}

	/// <summary>
	/// <see cref="EditingFilesViewModel.CloseEditor" />: a file closed after its window, as on the way to the favorites,
	/// leaves the cache with its view.
	/// </summary>
	[AvaloniaTest]
	public void CloseEditor_After_The_Window_Closes_Forgets_The_View_Of_The_File()
	{
		// Arrange
		FileDto dto = ItemDtoFactory.CreateFileDto();

		IDataTemplate template = Substitute.For<IDataTemplate, IViewCache>();

		template
			.Match(Arg.Any<object?>())
			.Returns(x => x.Arg<object?>() is FileDto);

		template
			.Build(Arg.Any<object?>())
			.Returns(_ => new Border());

		using AutoMock mock = AutoMock.GetLoose();

		EditingFilesViewModel viewModel = mock.Create<EditingFilesViewModel>();

		viewModel.OpenInEditor(dto);

		Window window = new()
		{
			Content = new EditingFilesView
			{
				DataContext = viewModel
			},
			Height = 600.0,
			Width = 800.0
		};

		// The application keeps the template among its own, which the tests do without.
		window
			.DataTemplates
			.Add(template);

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		window.Close();

		// Act
		viewModel.CloseEditor(dto);

		// Assert
		((IViewCache)template)
			.Received(1)
			.Remove(dto);
	}

	/// <summary>
	/// <see cref="EditingFilesViewModel.CloseTabFromOutside" />: what is typed on after the tab has closed stays out of the
	/// text of the tab in its place.
	/// </summary>
	[AvaloniaTest]
	public void CloseTabFromOutside_Keeps_The_Typing_Out_Of_The_Next_Text()
	{
		// Arrange
		FakeTimeProvider time = new();

		FileDto[] files = [.. ItemDtoFactory.CreateFileDtos(count: 2)];

		Dictionary<FileDto, DocumentEditorView> editors = files.ToDictionary(static x => x, _ => new DocumentEditorView
		{
			Document = new TextDocument(),
			RunOnce = (action, delay) => time.CreateTimer(_ => action(), null, delay, Timeout.InfiniteTimeSpan)
		});

		using AutoMock mock = AutoMock.GetLoose();

		EditingFilesViewModel viewModel = mock.Create<EditingFilesViewModel>();

		files.ForEach(viewModel.OpenInEditor);

		viewModel.SelectedIndex = 0;

		Window window = new()
		{
			Content = new EditingFilesView
			{
				DataContext = viewModel
			},
			Height = 600.0,
			Width = 800.0
		};

		// The application keeps the template among its own, which the tests do without.
		window
			.DataTemplates
			.Add(new FuncDataTemplate<FileDto>((x, _) => editors[x]));

		window.Show();

		time.RunJobsFor(PastThePause);

		// Act
		viewModel.CloseTabFromOutside(files[0]);

		time.RunJobsFor(PastThePause);

		window.KeyTextInput("typed");

		// Assert
		editors[files[1]].Document!.Text
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="EditingFilesViewModel.PreviousFile" />: after the tabs come back, Ctrl+Tab goes to the tab of the
	/// previous file.
	/// </summary>
	[AvaloniaTest]
	public void CtrlTab_After_Restore_Goes_To_The_Previous_File()
	{
		// Arrange
		// A kind with no editor keeps the content of the tab light.
		FileDto[] files = [.. ItemDtoFactory.CreateFileDtos(count: 3, kind: EntityKind.Folder)];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			WorkSession session = new()
			{
				EditorTabs = new()
				{
					Files = files,
					PreviousFile = files[1],
					SelectedFile = files[2]
				}
			};

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditingFilesViewModel viewModel = mock.Create<EditingFilesViewModel>();

		Window window = new()
		{
			Content = new EditingFilesView
			{
				DataContext = viewModel
			},
			Height = 600.0,
			Width = 800.0
		};

		window.Show();

		// The tabs come back to the shown view, as when the editor window loads it.
		viewModel
			.RestoreTabsCommand
			.Execute(null);

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.Control);

		window.KeyReleaseQwerty(PhysicalKey.Tab, RawInputModifiers.Control);

		// Assert
		viewModel.SelectedIndex
			.Should()
			.Be(1);
	}

	/// <summary>
	/// <see cref="EditingFilesViewModel.PreviousFile" />: a selected tab leaves the file of the tab selected before it as
	/// the previous one.
	/// </summary>
	[AvaloniaTest]
	public void PreviousFile_Follows_The_Selected_Tab()
	{
		// Arrange
		// A kind with no editor keeps the content of the tab light.
		FileDto[] files = [.. ItemDtoFactory.CreateFileDtos(count: 2, kind: EntityKind.Folder)];

		using AutoMock mock = AutoMock.GetLoose();

		EditingFilesViewModel viewModel = mock.Create<EditingFilesViewModel>();

		viewModel
			.Items
			.AddRange(files);

		Window window = new()
		{
			Content = new EditingFilesView
			{
				DataContext = viewModel
			},
			Height = 600.0,
			Width = 800.0
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		viewModel.SelectedIndex = 1;

		// Assert
		viewModel.PreviousFile
			.Should()
			.BeSameAs(files[0]);
	}

	/// <summary>
	/// <see cref="ExplorerItemDtoBase.Name" />: a long name of a file is cut at the width of a tab header and shown whole in
	/// a tip.
	/// </summary>
	[AvaloniaTest]
	public void Tabs_Trim_A_Long_File_Name_With_A_Tip()
	{
		// Arrange
		// A kind with no editor keeps the content of the tab light.
		FileDto dto = ItemDtoFactory.CreateFileDto(kind: EntityKind.Folder);

		dto.Name = RandomString.Create(200);

		using AutoMock mock = AutoMock.GetLoose();

		EditingFilesViewModel viewModel = mock.Create<EditingFilesViewModel>();

		viewModel.OpenInEditor(dto);

		Window window = new()
		{
			Content = new EditingFilesView
			{
				DataContext = viewModel
			},
			Height = 600.0,
			Width = 800.0
		};

		// Act
		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		TextBlock header = window
			.GetVisualDescendants()
			.OfType<DocumentTabControl>()
			.Single()
			.ContainerFromIndex(0)!
			.GetVisualDescendants()
			.OfType<TextBlock>()
			.Single(x => x.Text == dto.Name);

		ToolTip.GetTip(header)
			.Should()
			.Be(dto.Name);
	}
	#endregion
}
