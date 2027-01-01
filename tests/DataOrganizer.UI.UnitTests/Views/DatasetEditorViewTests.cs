using Autofac;
using Autofac.Extras.Moq;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Database.Repository.Dto;
using DataOrganizer.Database.Repository.Interfaces.Database;
using DataOrganizer.Documents.DatasetRecords.Dto;
using DataOrganizer.Documents.DatasetRecords.Messages;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Documents.Editor.Messages;
using DataOrganizer.Documents.Editor.Services;
using DataOrganizer.Documents.FileContents.Dto;
using DataOrganizer.Documents.FileContents.Enums;
using DataOrganizer.Documents.FileContents.Interfaces;
using DataOrganizer.Documents.FileContents.Services;
using DataOrganizer.Documents.UnitTests.Editor.TestHelpers.Factories;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Factories;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.Security.Helpers;
using DataOrganizer.Security.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Interfaces;
using DataOrganizer.Shared.Services;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.UI.Behaviors;
using DataOrganizer.UI.Services.Views;
using DataOrganizer.UI.UnitTests.TestHelpers;
using DataOrganizer.UI.UnitTests.TestHelpers.Attributes;
using DataOrganizer.UI.UnitTests.TestHelpers.Factories;
using DataOrganizer.UI.ViewModels;
using DataOrganizer.UI.Views;
using Material.Icons;
using Material.Icons.Avalonia;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reactive.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.UI.UnitTests.Views;

/// <summary>
/// Tests of <see cref="DatasetEditorView" /> type.
/// </summary>
[TestFixture]
internal sealed class DatasetEditorViewTests
{
	#region Data
	/// <summary>
	/// Name of the template part of an expander that shows its header and expands it.
	/// </summary>
	private const string HeaderPartName = "PART_ToggleButton";

	/// <summary>
	/// Number of the records that the tests load.
	/// </summary>
	private const int RecordCount = 50;

	/// <summary>
	/// Class of the row of a record and of the header of a group, which the pointer and the selection fill.
	/// </summary>
	private const string RecordRowClass = "PointerOverBackgroundStyle";

	/// <summary>
	/// Name of the list of the records.
	/// </summary>
	private const string RecordsHostName = "RecordsHost";

	/// <summary>
	/// Name of the scroll viewer of the records.
	/// </summary>
	private const string RecordsScrollerName = "RecordsScroller";

	/// <summary>
	/// Index of the record that a scroll brings to the top, one that the list shows from the start.
	/// </summary>
	private const int ScrolledRecordIndex = 5;

	/// <summary>
	/// Class of the row of the selected record.
	/// </summary>
	private const string SelectedClass = "selected";

	/// <summary>
	/// Index of the stored record at the top.
	/// </summary>
	private const int StoredRecordIndex = 30;

	/// <summary>
	/// Distance from the top edge of the record at the top to the top of the list.
	/// </summary>
	private const double WithinRecordOffset = 7.0;

	/// <summary>
	/// Real time longer than an expander of a group takes to change its height.
	/// </summary>
	private static readonly TimeSpan AnimationTime = TimeSpan.FromSeconds(1.0);

	/// <summary>
	/// Time longer than the pause after which a scroll is saved.
	/// </summary>
	private static readonly TimeSpan PastThePause = TimeSpan.FromSeconds(1.0);
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="DatasetEditorViewModel.AddValueCoreAsync" />: a record added with a scroll at the end of a list scrolled to
	/// its top comes to the bottom of the list.
	/// </summary>
	[AvaloniaTest]
	public async Task AddValueCoreAsync_Brings_A_Record_Added_At_The_End_Into_View()
	{
		// Arrange
		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			IFileContentsWriter fileContentsWriter = Substitute.For<IFileContentsWriter>();

			SystemTextJsonSerializer serializer = new();

			ValidatedContents contents = new()
			{
				Contents = serializer.SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(RecordCount)),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The dataset has no stored place yet.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns((string?)null);

			fileContentsWriter
				.WriteAsync(default, default, default!, default, default)
				.ReturnsForAnyArgs(new FileContentsWriting
				{
					Status = FileContentsWriteStatus.Written
				});

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder.RegisterInstance(fileContentsWriter);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ScrollViewer recordsScroller = sut.GetControl<ScrollViewer>(RecordsScrollerName);

		Show(sut);

		WaitUntilFollowed(time, viewModel);

		// Act
		Task adding = viewModel.AddValueCoreAsync("Added", null, scrollToRecord: true);

		await Dispatcher
			.UIThread
			.RunJobsUntilAsync(() => adding.IsCompleted);

		await adding;

		// Assert
		FindRecordBottom(recordsScroller, viewModel.Records[^1])
			.Should()
			.BeApproximately(recordsScroller.Viewport.Height, 0.5);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.AddValueCoreAsync" />: a record added with a scroll to a collapsed group in view, below
	/// the list, comes to the bottom of the list once the group has opened.
	/// </summary>
	[AvaloniaTest]
	public async Task AddValueCoreAsync_Brings_A_Record_Added_To_A_Collapsed_Group_Into_View()
	{
		// Arrange
		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			IFileContentsWriter fileContentsWriter = Substitute.For<IFileContentsWriter>();

			SystemTextJsonSerializer serializer = new();

			// The collapsed group shows in the list, and its records, once it opens, reach far below it.
			DatasetRecordBase[] records =
			[
				.. DatasetRecordFactory.CreateValueRecords(2),
				new RecordsGroup
				{
					Children = [.. DatasetRecordFactory.CreateValueRecords(10)]
				},
				.. DatasetRecordFactory.CreateValueRecords(RecordCount)
			];

			ValidatedContents contents = new()
			{
				Contents = serializer.SerializeToUtf8Bytes(records),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The dataset has no stored place yet.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns((string?)null);

			fileContentsWriter
				.WriteAsync(default, default, default!, default, default)
				.ReturnsForAnyArgs(new FileContentsWriting
				{
					Status = FileContentsWriteStatus.Written
				});

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder.RegisterInstance(fileContentsWriter);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ScrollViewer recordsScroller = sut.GetControl<ScrollViewer>(RecordsScrollerName);

		Show(sut);

		WaitUntilFollowed(time, viewModel);

		RecordsGroup group = viewModel
			.Records
			.OfType<RecordsGroup>()
			.Single();

		// Act
		Task adding = viewModel.AddValueCoreAsync(
			"Added",
			group,
			scrollToRecord: true);

		await WaitForGroupsAsync(viewModel, isExpanded: true);

		await adding;

		// Assert
		FindRecordBottom(recordsScroller, group.Children[^1])
			.Should()
			.BeApproximately(recordsScroller.Viewport.Height, 0.5);
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: a click on a scroll button of the toolbar brings the list to that edge.
	/// </summary>
	[AvaloniaTest]
	public void Click_Brings_The_List_To_The_Edge([Values] bool toEnd)
	{
		// Arrange
		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			SystemTextJsonSerializer serializer = new();

			ValidatedContents contents = new()
			{
				Contents = serializer.SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(RecordCount)),
				IsValid = true
			};

			DatasetEditorState state = new()
			{
				TopRecordIndex = StoredRecordIndex,
				WithinRecordOffset = WithinRecordOffset
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns(serializer.Serialize(state));

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ScrollViewer recordsScroller = sut.GetControl<ScrollViewer>(RecordsScrollerName);

		Show(sut);

		// The list starts in the middle, so either edge is a move away.
		time.RunJobsUntil(() => viewModel.IsInitialized);

		MaterialIconKind icon = toEnd ? MaterialIconKind.ArrowCollapseDown : MaterialIconKind.ArrowCollapseUp;

		Button button = sut
			.GetLogicalDescendants()
			.OfType<Button>()
			.Single(x => x.Content is MaterialIcon { Kind: var kind } && kind == icon);

		// Act
		Click(button);

		// Assert
		double edge = toEnd ? recordsScroller.Extent.Height - recordsScroller.Viewport.Height : 0.0;

		recordsScroller.Offset.Y
			.Should()
			.BeApproximately(edge, 0.5);
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: a click on the button of the toolbar that collapses all the groups, while the list
	/// is scrolled into the group at the top, shows that group from its start at the top.
	/// </summary>
	[AvaloniaTest]
	public async Task Click_On_Collapse_All_Shows_The_Group_At_The_Top_From_Its_Start()
	{
		// Arrange
		FakeTimeProvider time = new();

		// A group that collapses far shorter than the part of it above the top of the list.
		const int topIndex = 10;

		const double withinRecordOffset = 60.0;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			IFileContentsWriter fileContentsWriter = Substitute.For<IFileContentsWriter>();

			SystemTextJsonSerializer serializer = new();

			// Every other record is an expanded group of six records.
			DatasetRecordBase[] records =
			[
				.. Enumerable
					.Range(0, RecordCount)
					.Select(DatasetRecordBase (x) => x % 2 == 0
						? new RecordsGroup
						{
							Children = [.. DatasetRecordFactory.CreateValueRecords(6)],
							IsExpanded = true
						}
						: new ValueRecord())
			];

			ValidatedContents contents = new()
			{
				Contents = serializer.SerializeToUtf8Bytes(records),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The dataset has no stored place yet.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns((string?)null);

			fileContentsWriter
				.WriteAsync(default, default, default!, default, default)
				.ReturnsForAnyArgs(new FileContentsWriting
				{
					Status = FileContentsWriteStatus.Written
				});

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder.RegisterInstance(fileContentsWriter);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ItemsControl recordsHost = sut.GetControl<ItemsControl>(RecordsHostName);

		ScrollViewer recordsScroller = sut.GetControl<ScrollViewer>(RecordsScrollerName);

		Show(sut);

		WaitUntilFollowed(time, viewModel);

		ScrollToRecord(recordsHost, recordsScroller, topIndex, withinRecordOffset);

		Button button = sut
			.GetLogicalDescendants()
			.OfType<Button>()
			.Single(static x => x.Content is MaterialIcon { Kind: MaterialIconKind.ChevronDoubleUp });

		// Act
		Click(button);

		await WaitForGroupsAsync(viewModel, isExpanded: false);

		// Assert
		FindRecordTop(recordsHost, recordsScroller, topIndex)
			.Should()
			.BeApproximately(0.0, 0.5);
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: a click on the button of the toolbar that expands or collapses all the groups
	/// changes the height of the groups above and below the record at the top, and that record stays where it was.
	/// </summary>
	[AvaloniaTest]
	public async Task Click_On_Expand_Or_Collapse_All_Keeps_The_Record_At_The_Top([Values] bool expand)
	{
		// Arrange
		FakeTimeProvider time = new();

		// A record between two groups.
		const int topIndex = 11;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			IFileContentsWriter fileContentsWriter = Substitute.For<IFileContentsWriter>();

			SystemTextJsonSerializer serializer = new();

			// Every other record is a group of three records, which the click expands or collapses.
			DatasetRecordBase[] records =
			[
				.. Enumerable
					.Range(0, RecordCount)
					.Select(DatasetRecordBase (x) => x % 2 == 0
						? new RecordsGroup
						{
							Children = [.. DatasetRecordFactory.CreateValueRecords(3)],
							IsExpanded = !expand
						}
						: new ValueRecord())
			];

			ValidatedContents contents = new()
			{
				Contents = serializer.SerializeToUtf8Bytes(records),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The dataset has no stored place yet.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns((string?)null);

			fileContentsWriter
				.WriteAsync(default, default, default!, default, default)
				.ReturnsForAnyArgs(new FileContentsWriting
				{
					Status = FileContentsWriteStatus.Written
				});

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder.RegisterInstance(fileContentsWriter);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ItemsControl recordsHost = sut.GetControl<ItemsControl>(RecordsHostName);

		ScrollViewer recordsScroller = sut.GetControl<ScrollViewer>(RecordsScrollerName);

		Show(sut);

		WaitUntilFollowed(time, viewModel);

		ScrollToRecord(recordsHost, recordsScroller, topIndex);

		MaterialIconKind icon = expand ? MaterialIconKind.ChevronDoubleDown : MaterialIconKind.ChevronDoubleUp;

		Button button = sut
			.GetLogicalDescendants()
			.OfType<Button>()
			.Single(x => x.Content is MaterialIcon { Kind: var kind } && kind == icon);

		// Act
		Click(button);

		await WaitForGroupsAsync(viewModel, expand);

		// Assert
		FindRecordTop(recordsHost, recordsScroller, topIndex)
			.Should()
			.BeApproximately(-WithinRecordOffset, 0.5);
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: a group expanded or collapsed by a click on its chevron saves the records as a
	/// change of the view.
	/// </summary>
	[AvaloniaTest]
	public async Task Click_On_The_Chevron_Of_A_Group_Saves_A_View_Change()
	{
		// Arrange
		FakeTimeProvider time = new();

		IFileContentsWriter fileContentsWriter = Substitute.For<IFileContentsWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			SystemTextJsonSerializer serializer = new();

			DatasetRecordBase[] records =
			[
				new RecordsGroup
				{
					Children = [.. DatasetRecordFactory.CreateValueRecords(2)],
					Name = "Group"
				}
			];

			ValidatedContents contents = new()
			{
				Contents = serializer.SerializeToUtf8Bytes(records),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			fileContentsWriter
				.WriteAsync(default, default, default!, default, default)
				.ReturnsForAnyArgs(new FileContentsWriting
				{
					Status = FileContentsWriteStatus.Written
				});

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder.RegisterInstance(fileContentsWriter);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		Show(sut);

		time.RunJobsUntil(() => viewModel.IsInitialized && FindGroupExpander(sut, "Group") is not null);

		ToggleButton chevron = FindChevron(FindGroupExpander(sut, "Group")!);

		// Act
		Click(chevron);

		time.RunJobsFor(PastThePause);

		// Assert
		await fileContentsWriter
			.Received(1)
			.WriteAsync(
				Arg.Any<Guid>(),
				Arg.Any<Guid?>(),
				Arg.Any<byte[]>(),
				FileContentsChange.View,
				Arg.Any<CancellationToken>());
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: a click on the chevron of a group inside another one saves the records once, not
	/// once more for the outer group.
	/// </summary>
	[AvaloniaTest]
	public async Task Click_On_The_Chevron_Of_A_Nested_Group_Saves_Once()
	{
		// Arrange
		FakeTimeProvider time = new();

		IFileContentsWriter fileContentsWriter = Substitute.For<IFileContentsWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			SystemTextJsonSerializer serializer = new();

			DatasetRecordBase[] records =
			[
				new RecordsGroup
				{
					Children =
					[
						new RecordsGroup
						{
							Children = [.. DatasetRecordFactory.CreateValueRecords(2)],
							Name = "Inner"
						}
					],
					Name = "Outer"
				}
			];

			ValidatedContents contents = new()
			{
				Contents = serializer.SerializeToUtf8Bytes(records),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			fileContentsWriter
				.WriteAsync(default, default, default!, default, default)
				.ReturnsForAnyArgs(new FileContentsWriting
				{
					Status = FileContentsWriteStatus.Written
				});

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder.RegisterInstance(fileContentsWriter);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		Show(sut);

		time.RunJobsUntil(() => viewModel.IsInitialized && FindGroupExpander(sut, "Inner") is not null);

		ToggleButton chevron = FindChevron(FindGroupExpander(sut, "Inner")!);

		// Act
		Click(chevron);

		time.RunJobsFor(PastThePause);

		// Assert
		await fileContentsWriter
			.Received(1)
			.WriteAsync(
				Arg.Any<Guid>(),
				Arg.Any<Guid?>(),
				Arg.Any<byte[]>(),
				FileContentsChange.View,
				Arg.Any<CancellationToken>());
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: a single click on the edge of the header of a group, away from its name and its
	/// chevron, leaves the group expanded, as a single click on its name does.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_The_Edge_Of_The_Header_Of_A_Group_Leaves_It_Expanded()
	{
		// Arrange
		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			DatasetRecordBase[] records =
			[
				new RecordsGroup
				{
					Children = [.. DatasetRecordFactory.CreateValueRecords("First", "Second")],
					IsExpanded = true,
					Name = "Group"
				}
			];

			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(records),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The dataset has no stored place yet.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns((string?)null);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		Window window = Show(sut);

		time.RunJobsUntil(() => viewModel.IsInitialized && FindGroupExpander(sut, "Group") is not null);

		Expander expander = FindGroupExpander(sut, "Group")!;

		Grid header = FindRow(expander);

		// The edge lies 1 px under the top of the header, inside the padding of its field.
		Point point = header
			.TranslatePoint(new Point(header.Bounds.Width / 2.0, 1.0), window)!
			.Value;

		// Act
		window.Click(point);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		expander.IsExpanded
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="RecordsGroup.IsExpanded" />: a group expanded or collapsed by code, with the pointer elsewhere, saves
	/// nothing through its expander.
	/// </summary>
	[AvaloniaTest]
	public async Task IsExpanded_Changed_By_Code_Saves_Nothing()
	{
		// Arrange
		FakeTimeProvider time = new();

		IFileContentsWriter fileContentsWriter = Substitute.For<IFileContentsWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			SystemTextJsonSerializer serializer = new();

			DatasetRecordBase[] records =
			[
				new RecordsGroup
				{
					Children = [.. DatasetRecordFactory.CreateValueRecords(2)],
					Name = "Group"
				}
			];

			ValidatedContents contents = new()
			{
				Contents = serializer.SerializeToUtf8Bytes(records),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder.RegisterInstance(fileContentsWriter);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		Window window = Show(sut);

		time.RunJobsUntil(() => viewModel.IsInitialized && FindGroupExpander(sut, "Group") is not null);

		// The pointer rests in a corner of the window, away from the group.
		window.MouseMove(new Point(window.Width - 1.0, window.Height - 1.0));

		RecordsGroup group = (RecordsGroup)viewModel.Records[0];

		// Act
		group.IsExpanded = false;

		time.RunJobsFor(PastThePause);

		// Assert
		await fileContentsWriter
			.DidNotReceiveWithAnyArgs()
			.WriteAsync(default, default, default!, default, default);
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: Home or End pressed right after the editor is shown, with no click on it, brings the
	/// list to that edge.
	/// </summary>
	[AvaloniaTest]
	public void Key_Right_After_The_Editor_Is_Shown_Brings_The_List_To_The_Edge([Values] bool toEnd)
	{
		// Arrange
		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			SystemTextJsonSerializer serializer = new();

			ValidatedContents contents = new()
			{
				Contents = serializer.SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(Enumerable.Repeat("Value", RecordCount))),
				IsValid = true
			};

			DatasetEditorState state = new()
			{
				TopRecordIndex = StoredRecordIndex,
				WithinRecordOffset = WithinRecordOffset
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns(serializer.Serialize(state));

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ScrollViewer recordsScroller = sut.GetControl<ScrollViewer>(RecordsScrollerName);

		Window window = Show(sut);

		// The list starts in the middle, so either edge is a move away.
		time.RunJobsUntil(() => viewModel.IsInitialized);

		// Act
		window.KeyPressQwerty(toEnd ? PhysicalKey.End : PhysicalKey.Home, RawInputModifiers.None);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		double edge = toEnd ? recordsScroller.Extent.Height - recordsScroller.Viewport.Height : 0.0;

		recordsScroller.Offset.Y
			.Should()
			.BeApproximately(edge, 0.5);
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: Tab from the list stops at the chevron of a group, not at the button of the
	/// expander around its header.
	/// </summary>
	[AvaloniaTest]
	public void Key_Tab_From_The_List_Stops_At_The_Chevron_Of_A_Group()
	{
		// Arrange
		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			DatasetRecordBase[] records =
			[
				new RecordsGroup
				{
					Children = [.. DatasetRecordFactory.CreateValueRecords("First", "Second")],
					IsExpanded = true,
					Name = "Group"
				}
			];

			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(records),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The dataset has no stored place yet.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns((string?)null);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		ScrollViewer recordsScroller = sut.GetControl<ScrollViewer>(RecordsScrollerName);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(recordsScroller)
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		Window window = Show(sut);

		time.RunJobsUntil(() => viewModel.IsInitialized && FindGroupExpander(sut, "Group") is not null);

		recordsScroller.Focus();

		// Act
		window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		window.FocusManager.GetFocusedElement()
			.Should()
			.BeSameAs(FindChevron(FindGroupExpander(sut, "Group")!));
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: Home or End pressed with the focus on a button of a record brings the list to that
	/// edge.
	/// </summary>
	[AvaloniaTest]
	public void Key_With_The_Focus_In_A_Record_Brings_The_List_To_The_Edge([Values] bool toEnd)
	{
		// Arrange
		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			SystemTextJsonSerializer serializer = new();

			// The records have values, so their copy buttons are enabled.
			ValidatedContents contents = new()
			{
				Contents = serializer.SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(Enumerable.Repeat("Value", RecordCount))),
				IsValid = true
			};

			DatasetEditorState state = new()
			{
				TopRecordIndex = StoredRecordIndex,
				WithinRecordOffset = WithinRecordOffset
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns(serializer.Serialize(state));

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ItemsControl recordsHost = sut.GetControl<ItemsControl>(RecordsHostName);

		ScrollViewer recordsScroller = sut.GetControl<ScrollViewer>(RecordsScrollerName);

		Window window = Show(sut);

		// The list starts in the middle, so either edge is a move away.
		time.RunJobsUntil(() => viewModel.IsInitialized);

		Button copy = recordsHost
			.ContainerFromIndex(StoredRecordIndex)!
			.GetVisualDescendants()
			.OfType<Button>()
			.First(static x => x.Content is MaterialIcon { Kind: MaterialIconKind.ContentCopy });

		Click(copy);

		// Act
		window.KeyPressQwerty(toEnd ? PhysicalKey.End : PhysicalKey.Home, RawInputModifiers.None);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		double edge = toEnd ? recordsScroller.Extent.Height - recordsScroller.Viewport.Height : 0.0;

		recordsScroller.Offset.Y
			.Should()
			.BeApproximately(edge, 0.5);
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: Home or End pressed with the focus on a button of the toolbar, outside the list,
	/// brings the list to that edge.
	/// </summary>
	[AvaloniaTest]
	public void Key_With_The_Focus_On_The_Toolbar_Brings_The_List_To_The_Edge([Values] bool toEnd)
	{
		// Arrange
		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			SystemTextJsonSerializer serializer = new();

			ValidatedContents contents = new()
			{
				Contents = serializer.SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(Enumerable.Repeat("Value", RecordCount))),
				IsValid = true
			};

			DatasetEditorState state = new()
			{
				TopRecordIndex = StoredRecordIndex,
				WithinRecordOffset = WithinRecordOffset
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns(serializer.Serialize(state));

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ScrollViewer recordsScroller = sut.GetControl<ScrollViewer>(RecordsScrollerName);

		Window window = Show(sut);

		// The list starts in the middle, so either edge is a move away.
		time.RunJobsUntil(() => viewModel.IsInitialized);

		// The first button of the toolbar, as after a click on it.
		sut
			.GetVisualDescendants()
			.OfType<Button>()
			.First()
			.Focus();

		// Act
		window.KeyPressQwerty(toEnd ? PhysicalKey.End : PhysicalKey.Home, RawInputModifiers.None);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		double edge = toEnd ? recordsScroller.Extent.Height - recordsScroller.Viewport.Height : 0.0;

		recordsScroller.Offset.Y
			.Should()
			.BeApproximately(edge, 0.5);
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: shown again with fewer records, the list does not save the scroll its layout makes
	/// to fit them.
	/// </summary>
	[AvaloniaTest]
	public async Task Loaded_Again_Does_Not_Save_The_Scroll_Of_The_Layout()
	{
		// Arrange
		FakeTimeProvider time = new();

		const int keptCount = 10;

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(RecordCount)),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The dataset has no stored place yet.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns((string?)null);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		string? reported = null;

		viewModel.Initialize(EmbeddedEditorSetupFactory.CreateSetup(setEditorStateCallback: x => reported = x));

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ItemsControl recordsHost = sut.GetControl<ItemsControl>(RecordsHostName);

		ScrollViewer recordsScroller = sut.GetControl<ScrollViewer>(RecordsScrollerName);

		Window window = Show(sut);

		WaitUntilFollowed(time, viewModel);

		ScrollToRecord(recordsHost, recordsScroller, ScrolledRecordIndex);

		time.RunJobsFor(PastThePause);

		window.Content = null;

		Dispatcher
			.UIThread
			.RunJobs();

		// The records left no longer reach the place, so the layout of the list scrolls it up as it is shown again.
		while (viewModel.Records.Count > keptCount)
		{
			viewModel
				.Records
				.RemoveAt(viewModel.Records.Count - 1);
		}

		// Act
		window.Content = sut;

		time.RunJobsFor(PastThePause);

		// Assert
		await dbAccess
			.Received(1)
			.UpdateFileEditorStateAsync(Arg.Any<Guid>(), Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: shown again, the list keeps the place it was left at instead of going back to
	/// the stored record.
	/// </summary>
	[AvaloniaTest]
	public void Loaded_Again_Keeps_The_Place_Of_The_List()
	{
		// Arrange
		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			SystemTextJsonSerializer serializer = new();

			ValidatedContents contents = new()
			{
				Contents = serializer.SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(RecordCount)),
				IsValid = true
			};

			DatasetEditorState state = new()
			{
				TopRecordIndex = StoredRecordIndex,
				WithinRecordOffset = WithinRecordOffset
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns(serializer.Serialize(state));

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ItemsControl recordsHost = sut.GetControl<ItemsControl>(RecordsHostName);

		ScrollViewer recordsScroller = sut.GetControl<ScrollViewer>(RecordsScrollerName);

		Window window = Show(sut);

		time.RunJobsUntil(() => viewModel.IsInitialized);

		// Hidden before the pause after the scroll ends, so the place shown differs from the stored one.
		ScrollToRecord(recordsHost, recordsScroller, StoredRecordIndex + 1);

		Dispatcher
			.UIThread
			.RunJobs();

		window.Content = null;

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		window.Content = sut;

		time.RunJobsFor(PastThePause);

		// Assert
		FindRecordTop(recordsHost, recordsScroller, StoredRecordIndex + 1)
			.Should()
			.BeApproximately(-WithinRecordOffset, 0.5);
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: shown, the list brings back to the top the record of the state it is given,
	/// and the stored state is left unread.
	/// </summary>
	[AvaloniaTest]
	public async Task Loaded_Brings_Back_The_Given_State()
	{
		// Arrange
		FakeTimeProvider time = new();

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(RecordCount)),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		viewModel.Initialize(EmbeddedEditorSetupFactory.CreateSetup(
			initialEditorState: new SystemTextJsonSerializer().Serialize(new DatasetEditorState
			{
				TopRecordIndex = StoredRecordIndex,
				WithinRecordOffset = WithinRecordOffset
			})));

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ItemsControl recordsHost = sut.GetControl<ItemsControl>(RecordsHostName);

		ScrollViewer recordsScroller = sut.GetControl<ScrollViewer>(RecordsScrollerName);

		// Act
		Show(sut);

		time.RunJobsUntil(() => viewModel.IsInitialized);

		// Assert
		FindRecordTop(recordsHost, recordsScroller, StoredRecordIndex)
			.Should()
			.BeApproximately(-WithinRecordOffset, 0.5);

		await dbAccess
			.DidNotReceive()
			.GetFileEditorStateAsync(Arg.Any<Guid>());
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: shown, the list brings back to the top the stored record, scrolled as far into
	/// it as it was.
	/// </summary>
	[AvaloniaTest]
	public void Loaded_Brings_Back_The_Stored_Record()
	{
		// Arrange
		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			SystemTextJsonSerializer serializer = new();

			ValidatedContents contents = new()
			{
				Contents = serializer.SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(RecordCount)),
				IsValid = true
			};

			DatasetEditorState state = new()
			{
				TopRecordIndex = StoredRecordIndex,
				WithinRecordOffset = WithinRecordOffset
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns(serializer.Serialize(state));

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ItemsControl recordsHost = sut.GetControl<ItemsControl>(RecordsHostName);

		ScrollViewer recordsScroller = sut.GetControl<ScrollViewer>(RecordsScrollerName);

		// Act
		Show(sut);

		time.RunJobsUntil(() => viewModel.IsInitialized);

		// Assert
		FindRecordTop(recordsHost, recordsScroller, StoredRecordIndex)
			.Should()
			.BeApproximately(-WithinRecordOffset, 0.5);
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: the place the list is brought back to is not saved again, since nobody moved it.
	/// </summary>
	[AvaloniaTest]
	public async Task Loaded_Does_Not_Save_The_Restored_Place()
	{
		// Arrange
		FakeTimeProvider time = new();

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			SystemTextJsonSerializer serializer = new();

			ValidatedContents contents = new()
			{
				Contents = serializer.SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(RecordCount)),
				IsValid = true
			};

			DatasetEditorState state = new()
			{
				TopRecordIndex = StoredRecordIndex,
				WithinRecordOffset = WithinRecordOffset
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns(serializer.Serialize(state));

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		string? reported = null;

		viewModel.Initialize(EmbeddedEditorSetupFactory.CreateSetup(setEditorStateCallback: x => reported = x));

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		// Act
		Show(sut);

		time.RunJobsUntil(() => viewModel.IsInitialized);

		time.RunJobsFor(PastThePause);

		// Assert
		reported
			.Should()
			.BeNull();

		await dbAccess
			.DidNotReceive()
			.UpdateFileEditorStateAsync(Arg.Any<Guid>(), Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: the notes of the records and the groups get the identifier of the dataset.
	/// </summary>
	[AvaloniaTest]
	public void Loaded_Gives_The_Identifier_Of_The_Dataset_To_Its_Notes()
	{
		// Arrange
		Guid fileId = Guid.NewGuid();

		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(static builder =>
		{
			IFileContentsOpener contentsOpener = Substitute.For<IFileContentsOpener>();

			DatasetRecordBase[] records =
			[
				new KeyValueRecord
				{
					Key = "key",
					Note = "note",
					Value = "value"
				},
				new ValueRecord
				{
					Note = "note",
					Value = "value"
				},
				new RecordsGroup
				{
					Name = "group",
					Note = "note"
				}
			];

			contentsOpener
				.OpenAsync(default, default, default, default)
				.ReturnsForAnyArgs(new SystemTextJsonSerializer().SerializeToUtf8Bytes(records));

			builder.RegisterInstance(contentsOpener);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		viewModel.Initialize(EmbeddedEditorSetupFactory.CreateSetup(fileId));

		DatasetEditorView sut = new(viewModel);

		// Act
		Show(sut);

		WaitUntilFollowed(time, viewModel);

		// Assert
		sut.GetVisualDescendants().OfType<NoteView>().Select(static x => x.ObjectId)
			.Should()
			.Equal(fileId, fileId, fileId);
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: a stored state that cannot be read leaves the editor open.
	/// </summary>
	[AvaloniaTest]
	public void Loaded_Keeps_The_Editor_Open_For_A_Damaged_Stored_State()
	{
		// Arrange
		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(RecordCount)),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The stored state breaks off after its first character.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns("{");

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		// Act
		Show(sut);

		time.RunJobsUntil(() => viewModel.IsInitialized);

		time.RunJobsFor(PastThePause);

		// Assert
		viewModel.IsEditingEnabled
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: a shown group, its header and its chevron are named for UI Automation as the field
	/// of its header, by the name of the group, in an encrypted dataset too.
	/// </summary>
	[AvaloniaTest]
	public void Loaded_Names_A_Group_As_Its_Header_Field([Values] bool isEncrypted)
	{
		// Arrange
		FakeTimeProvider time = new();

		const string groupName = "Group";

		Guid? keeperId = isEncrypted
			? Guid.NewGuid()
			: null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			SystemTextJsonSerializer serializer = new();

			DatasetRecordBase[] records =
			[
				new RecordsGroup
				{
					Children = [.. DatasetRecordFactory.CreateValueRecords(2)],
					Name = groupName
				}
			];

			ValidatedContents contents = new()
			{
				Contents = serializer.SerializeToUtf8Bytes(records),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The contents of an encrypted dataset come back from the session key of its keeper as they were stored.
			if (keeperId is { } id)
			{
				IContentCipher contentCipher = Substitute.For<IContentCipher>();

				contentCipher
					.TryDecrypt(id, ContentIdentity.Contents, Arg.Any<byte[]>())
					.Returns(x => x.ArgAt<byte[]>(2));

				builder.RegisterInstance(contentCipher);
			}

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		viewModel.Initialize(EmbeddedEditorSetupFactory.CreateSetup(keeperId: keeperId));

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		// Act
		Show(sut);

		time.RunJobsUntil(() => viewModel.IsInitialized && FindGroupExpander(sut, groupName) is not null);

		// Assert
		Expander expander = FindGroupExpander(sut, groupName)!;

		DatasetFieldView field = expander
			.GetVisualDescendants()
			.OfType<DatasetFieldView>()
			.First(static x => x.Text == groupName);

		ToggleButton header = expander
			.GetVisualDescendants()
			.OfType<ToggleButton>()
			.Single(static x => x.Name == HeaderPartName);

		string? name = GetAutomationName(expander);

		name
			.Should()
			.Be(groupName);

		GetAutomationName(field)
			.Should()
			.Be(name);

		GetAutomationName(header)
			.Should()
			.Be(name);

		GetAutomationName(FindChevron(expander))
			.Should()
			.Be(name);
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: a dataset opened from the results of the search at a match in a note opens the note of
	/// the record with the match selected, and the text of the note has the focus in place of the list.
	/// </summary>
	[AvaloniaTest]
	public void Loaded_Opens_The_Note_That_Waits_For_The_Dataset()
	{
		// Arrange
		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsOpener contentsOpener = Substitute.For<IFileContentsOpener>();

			EditorTargetStore targets = new();

			// The list has not built the last record before it is shown.
			DatasetRecordBase[] records =
			[
				.. DatasetRecordFactory.CreateValueRecords(RecordCount),
				new ValueRecord
				{
					Note = "a needle",
					Value = "value"
				}
			];

			contentsOpener
				.OpenAsync(default, default, default, default)
				.ReturnsForAnyArgs(new SystemTextJsonSerializer().SerializeToUtf8Bytes(records));

			// The view model stands for a file without an identifier.
			targets.Set(Guid.Empty, EditorTargetFactory.CreateRecordTarget(
				name: null,
				query: TextQueryFactory.CreateTextQuery(),
				noteOffset: 2));

			builder.RegisterInstance<IEditorTargets>(targets);

			builder.RegisterInstance(contentsOpener);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// Act
		Show(sut);

		WaitUntilFollowed(time, viewModel);

		// Assert
		SelectableTextBlock text = FindOpenNote(sut).GetNoteText();

		text.SelectedText
			.Should()
			.Be("needle");

		text.IsFocused
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: a stored record beyond the end of the list leaves the list at its very top.
	/// </summary>
	[AvaloniaTest]
	public void Loaded_Shows_The_First_Records_For_A_Stored_Record_Beyond_The_List()
	{
		// Arrange
		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			SystemTextJsonSerializer serializer = new();

			ValidatedContents contents = new()
			{
				Contents = serializer.SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(RecordCount)),
				IsValid = true
			};

			DatasetEditorState state = new()
			{
				TopRecordIndex = RecordCount,
				WithinRecordOffset = WithinRecordOffset
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns(serializer.Serialize(state));

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ScrollViewer recordsScroller = sut.GetControl<ScrollViewer>(RecordsScrollerName);

		// Act
		Show(sut);

		time.RunJobsUntil(() => viewModel.IsInitialized);

		time.RunJobsFor(PastThePause);

		// Assert
		recordsScroller.Offset.Y
			.Should()
			.Be(0.0);
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: a dataset opened from the results of the search shows a group found, higher than the
	/// list, by its header in the middle instead of the stored place, keeps the new place and takes the focus.
	/// </summary>
	[AvaloniaTest]
	public async Task Loaded_Shows_The_Group_That_Waits_For_The_Dataset()
	{
		// Arrange
		FakeTimeProvider time = new();

		IEditorStateStore editorStateStore = Substitute.For<IEditorStateStore>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsOpener contentsOpener = Substitute.For<IFileContentsOpener>();

			EditorTargetStore targets = new();

			SystemTextJsonSerializer serializer = new();

			DatasetRecordBase[] records =
			[
				.. DatasetRecordFactory.CreateValueRecords(RecordCount),
				new RecordsGroup
				{
					Children = [.. DatasetRecordFactory.CreateValueRecords(RecordCount)],
					Name = "needle"
				}
			];

			contentsOpener
				.OpenAsync(default, default, default, default)
				.ReturnsForAnyArgs(serializer.SerializeToUtf8Bytes(records));

			editorStateStore
				.ReadAsync(Arg.Any<Guid>())
				.Returns(serializer.Serialize(new DatasetEditorState
				{
					TopRecordIndex = ScrolledRecordIndex,
					WithinRecordOffset = WithinRecordOffset
				}));

			// The view model stands for a file without an identifier.
			targets.Set(Guid.Empty, EditorTargetFactory.CreateRecordTarget(
				"needle",
				query: TextQueryFactory.CreateTextQuery(),
				isGroup: true));

			builder.RegisterInstance(editorStateStore);

			builder.RegisterInstance<IEditorTargets>(targets);

			builder.RegisterInstance(contentsOpener);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ScrollViewer recordsScroller = sut.GetControl<ScrollViewer>(RecordsScrollerName);

		// Act
		Show(sut);

		WaitUntilFollowed(time, viewModel);

		// Assert
		FindRowMiddle(recordsScroller, viewModel.Records[^1])
			.Should()
			.BeApproximately(recordsScroller.Viewport.Height / 2.0, 1.0);

		recordsScroller.IsFocused
			.Should()
			.BeTrue();

		await editorStateStore
			.Received(1)
			.WriteAsync(Arg.Any<Guid>(), Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: an input inside the open note of a record opens no menu of the record, leaves it
	/// unselected and its group expanded and starts no drag, while the menu of the note text opens where it belongs.
	/// </summary>
	[AvaloniaTest]
	[TestCaseSource(nameof(RecordNoteInputCases))]
	[NoteHost(typeof(DatasetEditorView))]
	public void NoteInput_Leaves_A_Record_Alone(
		DatasetRecordBase record,
		NoteInput input,
		int textMenuOpenings)
	{
		// Arrange
		FakeTimeProvider time = new();

		List<DatasetRecordDragEndedMessage> drags = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes<DatasetRecordBase[]>([record]),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The dataset has no stored place yet.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns((string?)null);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ItemsControl recordsHost = sut.GetControl<ItemsControl>(RecordsHostName);

		Window window = Show(sut);

		WaitUntilFollowed(time, viewModel);

		Control container = recordsHost.ContainerFromIndex(0)!;

		Grid row = FindRow(container);

		NoteView note = container
			.GetVisualDescendants()
			.OfType<NoteView>()
			.Single();

		note.OpenNote();

		WeakReferenceMessenger
			.Default
			.Register<List<DatasetRecordDragEndedMessage>, DatasetRecordDragEndedMessage>(
				drags,
				static (recipient, message) => recipient.Add(message));

		// Act
		int openings = note.Give(input);

		bool isRecordMenuOpen = row.ContextFlyout!.IsOpen;

		bool isTextMenuOpen = note.GetNoteText().ContextFlyout!.IsOpen;

		DatasetRecordBase? selected = viewModel.SelectedRecord;

		bool[] expanded = [.. viewModel.Records.OfType<RecordsGroup>().Select(static x => x.IsExpanded)];

		// Assert
		isRecordMenuOpen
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

		expanded
			.Should()
			.NotContain(false);

		drags
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: after a click on a button of a record, each press of PageDown scrolls the list a
	/// page further, though the record with the button has left the shown part of the list.
	/// </summary>
	[AvaloniaTest]
	public void PageDown_Scrolls_On_After_A_Click_On_A_Button_Of_A_Record()
	{
		// Arrange
		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			// The records have values, so their copy buttons are enabled.
			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(Enumerable.Repeat("Value", RecordCount))),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The dataset has no stored place yet.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns((string?)null);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ItemsControl recordsHost = sut.GetControl<ItemsControl>(RecordsHostName);

		ScrollViewer recordsScroller = sut.GetControl<ScrollViewer>(RecordsScrollerName);

		Window window = Show(sut);

		WaitUntilFollowed(time, viewModel);

		Button copy = recordsHost
			.ContainerFromIndex(0)!
			.GetVisualDescendants()
			.OfType<Button>()
			.First(static x => x.Content is MaterialIcon { Kind: MaterialIconKind.ContentCopy });

		Click(copy);

		// Act
		window.KeyPressQwerty(PhysicalKey.PageDown, RawInputModifiers.None);

		// The layout of the first page takes the record with the button off the shown part.
		Dispatcher
			.UIThread
			.RunJobs();

		window.KeyPressQwerty(PhysicalKey.PageDown, RawInputModifiers.None);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		recordsScroller.Offset.Y
			.Should()
			.BeApproximately(2.0 * recordsScroller.Viewport.Height, 0.5);
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: after the view leaves the window and comes back, as the view of a tab does when
	/// another tab is shown, a record dropped below another moves there and is saved as an edit.
	/// </summary>
	[AvaloniaTest]
	public async Task Pointer_Drag_Moves_A_Record_After_The_View_Is_Shown_Again()
	{
		// Arrange
		FakeTimeProvider time = new();

		const int targetIndex = 4;

		IFileContentsWriter fileContentsWriter = Substitute.For<IFileContentsWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(RecordCount)),
				IsValid = true
			};

			FileContentsWriting writing = new()
			{
				Status = FileContentsWriteStatus.Written
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The dataset has no stored place yet.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns((string?)null);

			fileContentsWriter
				.WriteAsync(Arg.Any<Guid>(), Arg.Any<Guid?>(), Arg.Any<byte[]>(), FileContentsChange.Edit, Arg.Any<CancellationToken>())
				.Returns(writing);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance(fileContentsWriter);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ItemsControl recordsHost = sut.GetControl<ItemsControl>(RecordsHostName);

		Window window = Show(sut);

		WaitUntilFollowed(time, viewModel);

		window.Content = null;

		Dispatcher
			.UIThread
			.RunJobs();

		window.Content = sut;

		time.RunJobsFor(PastThePause);

		DatasetRecordBase dragged = viewModel.Records[0];

		DatasetFieldView source = recordsHost
			.ContainerFromIndex(0)!
			.GetVisualDescendants()
			.OfType<DatasetFieldView>()
			.First();

		DatasetFieldView target = recordsHost
			.ContainerFromIndex(targetIndex)!
			.GetVisualDescendants()
			.OfType<DatasetFieldView>()
			.First();

		// Below the middle of the target, so the dragged record goes after it.
		Point below = target
			.TranslatePoint(new Point(target.Bounds.Width / 2.0, target.Bounds.Height * 0.8), window)!
			.Value;

		// Act
		window.DragAndDrop(window.CenterOf(source), below);

		// Assert
		viewModel.Records.IndexOf(dragged)
			.Should()
			.Be(targetIndex);

		await fileContentsWriter.Received(1).WriteAsync(
			Arg.Any<Guid>(),
			Arg.Any<Guid?>(),
			Arg.Any<byte[]>(),
			FileContentsChange.Edit,
			Arg.Any<CancellationToken>());
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: a record dragged while the list scrolls far under it, so that its view goes to
	/// show another record, moves below the record it is dropped on and is saved as an edit.
	/// </summary>
	[AvaloniaTest]
	public async Task Pointer_Drag_Moves_A_Record_Over_A_List_Scrolled_During_The_Drag()
	{
		// Arrange
		FakeTimeProvider time = new();

		const int targetIndex = 40;

		IFileContentsWriter fileContentsWriter = Substitute.For<IFileContentsWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(RecordCount)),
				IsValid = true
			};

			FileContentsWriting writing = new()
			{
				Status = FileContentsWriteStatus.Written
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The dataset has no stored place yet.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns((string?)null);

			fileContentsWriter
				.WriteAsync(Arg.Any<Guid>(), Arg.Any<Guid?>(), Arg.Any<byte[]>(), FileContentsChange.Edit, Arg.Any<CancellationToken>())
				.Returns(writing);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance(fileContentsWriter);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ItemsControl recordsHost = sut.GetControl<ItemsControl>(RecordsHostName);

		Window window = Show(sut);

		WaitUntilFollowed(time, viewModel);

		DatasetRecordBase dragged = viewModel.Records[0];

		DatasetFieldView source = recordsHost
			.ContainerFromIndex(0)!
			.GetVisualDescendants()
			.OfType<DatasetFieldView>()
			.First();

		Point from = window.CenterOf(source);

		// Far enough to start the drag, and away from the edge where the list scrolls by itself.
		Point started = from + new Point(0.0, 10.0);

		// Act
		window.MouseDown(from, MouseButton.Left);

		window.MouseMove(started, RawInputModifiers.LeftMouseButton);

		window.MouseMove(started, RawInputModifiers.LeftMouseButton);

		// The target comes up from below the bottom edge, a few records above it.
		recordsHost.ScrollIntoView(targetIndex + 3);

		DatasetFieldView target = recordsHost
			.ContainerFromIndex(targetIndex)!
			.GetVisualDescendants()
			.OfType<DatasetFieldView>()
			.First();

		// Below the middle of the target, so the dragged record goes after it.
		Point below = target
			.TranslatePoint(new Point(target.Bounds.Width / 2.0, target.Bounds.Height * 0.8), window)!
			.Value;

		window.MouseMove(below, RawInputModifiers.LeftMouseButton);

		window.MouseUp(below, MouseButton.Left);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		viewModel.Records.IndexOf(dragged)
			.Should()
			.Be(targetIndex);

		await fileContentsWriter.Received(1).WriteAsync(
			Arg.Any<Guid>(),
			Arg.Any<Guid?>(),
			Arg.Any<byte[]>(),
			FileContentsChange.Edit,
			Arg.Any<CancellationToken>());
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: the record at the top dragged further down gives its place on the screen to the next
	/// record, and the list does not follow it.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Drag_Of_The_Top_Record_Gives_Its_Place_To_The_Next_One()
	{
		// Arrange
		FakeTimeProvider time = new();

		const int topIndex = 10;

		const int targetIndex = 13;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			IFileContentsWriter fileContentsWriter = Substitute.For<IFileContentsWriter>();

			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(RecordCount)),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The dataset has no stored place yet.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns((string?)null);

			fileContentsWriter
				.WriteAsync(default, default, default!, default, default)
				.ReturnsForAnyArgs(new FileContentsWriting
				{
					Status = FileContentsWriteStatus.Written
				});

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance(fileContentsWriter);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ItemsControl recordsHost = sut.GetControl<ItemsControl>(RecordsHostName);

		ScrollViewer recordsScroller = sut.GetControl<ScrollViewer>(RecordsScrollerName);

		Window window = Show(sut);

		WaitUntilFollowed(time, viewModel);

		ScrollToRecord(recordsHost, recordsScroller, topIndex);

		Dispatcher
			.UIThread
			.RunJobs();

		DatasetRecordBase dragged = viewModel.Records[topIndex];

		DatasetFieldView source = recordsHost
			.ContainerFromIndex(topIndex)!
			.GetVisualDescendants()
			.OfType<DatasetFieldView>()
			.First();

		DatasetFieldView target = recordsHost
			.ContainerFromIndex(targetIndex)!
			.GetVisualDescendants()
			.OfType<DatasetFieldView>()
			.First();

		// Below the middle of the target, so the dragged record goes after it.
		Point below = target
			.TranslatePoint(new Point(target.Bounds.Width / 2.0, target.Bounds.Height * 0.8), window)!
			.Value;

		// Act
		window.DragAndDrop(window.CenterOf(source), below);

		// Assert
		viewModel.Records.IndexOf(dragged)
			.Should()
			.Be(targetIndex);

		FindRecordTop(recordsHost, recordsScroller, topIndex)
			.Should()
			.BeApproximately(-WithinRecordOffset, 0.5);
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: the pointer over the selected record keeps the fill the record has without it, the
	/// fill of the selection, not the one of the pointer.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Over_The_Selected_Record_Keeps_Its_Fill()
	{
		// Arrange
		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(Enumerable.Repeat("Value", RecordCount))),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The dataset has no stored place yet.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns((string?)null);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ItemsControl recordsHost = sut.GetControl<ItemsControl>(RecordsHostName);

		Window window = Show(sut);

		WaitUntilFollowed(time, viewModel);

		Control selected = recordsHost.ContainerFromIndex(1)!;

		Control other = recordsHost.ContainerFromIndex(2)!;

		window.Click(window.CenterOf(FindText(selected)));

		window.MouseMove(window.CenterOf(FindText(other)));

		Dispatcher
			.UIThread
			.RunJobs();

		Grid row = FindRow(selected);

		IBrush? selectionFill = row.Background;

		// Act
		window.MouseMove(window.CenterOf(FindText(selected)));

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		row.IsPointerOver
			.Should()
			.BeTrue();

		row.Background
			.Should()
			.NotBeNull()
			.And
			.BeSameAs(selectionFill);
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: a press of the left or the right button between two records of a group keeps the
	/// selected record and opens no menu, as a press between two records outside a group does.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Press_Between_The_Records_Of_A_Group_Keeps_The_Selection([Values(MouseButton.Left, MouseButton.Right)] MouseButton button)
	{
		// Arrange
		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			DatasetRecordBase[] records =
			[
				new RecordsGroup
				{
					Children = [.. DatasetRecordFactory.CreateValueRecords("First", "Second")],
					IsExpanded = true,
					Name = "Group"
				}
			];

			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(records),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The dataset has no stored place yet.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns((string?)null);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		Window window = Show(sut);

		time.RunJobsUntil(() => viewModel.IsInitialized && FindGroupExpander(sut, "Group") is not null);

		Control first = FindGroupExpander(sut, "Group")!
			.GetVisualDescendants()
			.OfType<ItemsControl>()
			.Single()
			.ContainerFromIndex(0)!;

		window.Click(window.CenterOf(FindText(first)));

		// The records inside a group stand 4 px apart: the press falls between the first and the second.
		Point point = first
			.TranslatePoint(new Point(first.Bounds.Width / 2.0, first.Bounds.Height + 2.0), window)!
			.Value;

		// Act
		window.Click(point, button);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		viewModel.SelectedRecord
			.Should()
			.BeSameAs(((RecordsGroup)viewModel.Records[0]).Children[0]);

		window.GetVisualDescendants().OfType<FlyoutPresenter>()
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: a press inside the open note of a record selects nothing.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Press_Inside_The_Note_Of_A_Record_Selects_Nothing()
	{
		// Arrange
		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			DatasetRecordBase[] records =
			[
				new ValueRecord
				{
					Note = "Note",
					Value = "Value"
				}
			];

			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(records),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The dataset has no stored place yet.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns((string?)null);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ItemsControl recordsHost = sut.GetControl<ItemsControl>(RecordsHostName);

		Show(sut);

		WaitUntilFollowed(time, viewModel);

		Control container = recordsHost.ContainerFromIndex(0)!;

		NoteView note = container
			.GetVisualDescendants()
			.OfType<NoteView>()
			.Single();

		note
			.NotePointerEnteredCommand
			.Execute(null);

		Dispatcher
			.UIThread
			.RunJobs();

		SelectableTextBlock noteText = note
			.GetLogicalDescendants()
			.OfType<SelectableTextBlock>()
			.Single();

		TopLevel popupRoot = TopLevel.GetTopLevel(noteText)!;

		// Act
		popupRoot.Click(popupRoot.CenterOf(noteText));

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		note.IsNoteOpen
			.Should()
			.BeTrue();

		viewModel.SelectedRecord
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: a press on another record moves the selection and its fill there.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Press_On_Another_Record_Moves_The_Selection()
	{
		// Arrange
		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(Enumerable.Repeat("Value", RecordCount))),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The dataset has no stored place yet.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns((string?)null);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ItemsControl recordsHost = sut.GetControl<ItemsControl>(RecordsHostName);

		Window window = Show(sut);

		WaitUntilFollowed(time, viewModel);

		Control first = recordsHost.ContainerFromIndex(0)!;

		Control second = recordsHost.ContainerFromIndex(1)!;

		window.Click(window.CenterOf(FindText(first)));

		// Act
		window.Click(window.CenterOf(FindText(second)));

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		viewModel.SelectedRecord
			.Should()
			.BeSameAs(viewModel.Records[1]);

		FindRow(first).Classes
			.Should()
			.NotContain(SelectedClass);

		FindRow(second).Classes
			.Should()
			.Contain(SelectedClass);
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: a press on the edge of a record inside a group, away from its texts and buttons,
	/// selects the record, not the group.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Press_On_The_Edge_Of_A_Record_Selects_It()
	{
		// Arrange
		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			DatasetRecordBase[] records =
			[
				new RecordsGroup
				{
					Children = [.. DatasetRecordFactory.CreateValueRecords("First", "Second")],
					IsExpanded = true,
					Name = "Group"
				}
			];

			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(records),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The dataset has no stored place yet.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns((string?)null);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		Window window = Show(sut);

		time.RunJobsUntil(() => viewModel.IsInitialized && FindGroupExpander(sut, "Group") is not null);

		Control second = FindGroupExpander(sut, "Group")!
			.GetVisualDescendants()
			.OfType<ItemsControl>()
			.Single()
			.ContainerFromIndex(1)!;

		// The edge lies 1 px under the top of the record, inside the padding of its field.
		Point point = second
			.TranslatePoint(new Point(second.Bounds.Width / 2.0, 1.0), window)!
			.Value;

		// Act
		window.Click(point);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		viewModel.SelectedRecord
			.Should()
			.BeSameAs(((RecordsGroup)viewModel.Records[0]).Children[1]);

		FindRow(second).Classes
			.Should()
			.Contain(SelectedClass);
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: a press on the name of a group, or on the edge of its header away from its name,
	/// selects the group and fills its header.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Press_Selects_The_Group_From_Its_Header([Values] bool onEdge)
	{
		// Arrange
		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			DatasetRecordBase[] records =
			[
				new RecordsGroup
				{
					Children = [.. DatasetRecordFactory.CreateValueRecords("First", "Second")],
					IsExpanded = true,
					Name = "Group"
				}
			];

			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(records),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The dataset has no stored place yet.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns((string?)null);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		Window window = Show(sut);

		time.RunJobsUntil(() => viewModel.IsInitialized && FindGroupExpander(sut, "Group") is not null);

		Expander expander = FindGroupExpander(sut, "Group")!;

		Grid header = FindRow(expander);

		// The edge lies 1 px under the top of the header, inside the padding of its field.
		Point point = onEdge
			? header.TranslatePoint(new Point(header.Bounds.Width / 2.0, 1.0), window)!.Value
			: window.CenterOf(FindText(expander));

		// Act
		window.Click(point);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		viewModel.SelectedRecord
			.Should()
			.BeSameAs(viewModel.Records[0]);

		FindRow(expander).Classes
			.Should()
			.Contain(SelectedClass);
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: a press of the left or the right button on the text of a record or on its button
	/// selects the record and fills its row.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Press_Selects_The_Record_Under_It([Values(MouseButton.Left, MouseButton.Right)] MouseButton button, [Values] bool onButton)
	{
		// Arrange
		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			// The records have values, so their copy buttons are enabled.
			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(Enumerable.Repeat("Value", RecordCount))),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The dataset has no stored place yet.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns((string?)null);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ItemsControl recordsHost = sut.GetControl<ItemsControl>(RecordsHostName);

		Window window = Show(sut);

		WaitUntilFollowed(time, viewModel);

		Control container = recordsHost.ContainerFromIndex(1)!;

		Visual target = onButton
			? container
				.GetVisualDescendants()
				.OfType<Button>()
				.First(static x => x.Content is MaterialIcon { Kind: MaterialIconKind.ContentCopy })
			: FindText(container);

		// Act
		window.Click(window.CenterOf(target), button);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		viewModel.SelectedRecord
			.Should()
			.BeSameAs(viewModel.Records[1]);

		FindRow(container).Classes
			.Should()
			.Contain(SelectedClass);
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: a press of the right button on the header of a group opens the menu of the group.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Right_Press_On_The_Header_Of_A_Group_Opens_Its_Menu()
	{
		// Arrange
		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			DatasetRecordBase[] records =
			[
				new RecordsGroup
				{
					Children = [.. DatasetRecordFactory.CreateValueRecords("First", "Second")],
					IsExpanded = true,
					Name = "Group"
				}
			];

			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(records),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The dataset has no stored place yet.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns((string?)null);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		Window window = Show(sut);

		time.RunJobsUntil(() => viewModel.IsInitialized && FindGroupExpander(sut, "Group") is not null);

		Point point = window.CenterOf(FindText(FindGroupExpander(sut, "Group")!));

		// Act
		window.Click(point, MouseButton.Right);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		window.GetVisualDescendants().OfType<FlyoutPresenter>()
			.Should()
			.ContainSingle()
			.Which
			.Content
			.Should()
			.BeAssignableTo<Control>()
			.Which
			.DataContext
			.Should()
			.BeSameAs(viewModel.Records[0]);
	}

	/// <summary>
	/// <see cref="EmbeddedEditorViewModelBase.Receive(OpenAtTargetMessage)" />: a match in the note of a record or a group of the
	/// open dataset opens that note with the match selected; Escape closes the note and gives the focus to the list.
	/// </summary>
	[AvaloniaTest]
	public void Receive_OpenAtTarget_Opens_The_Note_At_The_Match([Values] bool isGroup)
	{
		// Arrange
		FakeTimeProvider time = new();

		EditorTargetStore targets = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsOpener contentsOpener = Substitute.For<IFileContentsOpener>();

			// The record inside the group has a note of its own, which is not the one to open.
			DatasetRecordBase[] records =
			[
				.. DatasetRecordFactory.CreateValueRecords(RecordCount),
				new RecordsGroup
				{
					Children =
					[
						new ValueRecord
						{
							Note = isGroup ? "another" : "a needle",
							Value = "value"
						}
					],
					Name = "group",
					Note = isGroup ? "a needle" : "another"
				}
			];

			contentsOpener
				.OpenAsync(default, default, default, default)
				.ReturnsForAnyArgs(new SystemTextJsonSerializer().SerializeToUtf8Bytes(records));

			builder.RegisterInstance<IEditorTargets>(targets);

			builder.RegisterInstance(contentsOpener);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		Window window = Show(sut);

		WaitUntilFollowed(time, viewModel);

		targets.Set(viewModel.FileId, EditorTargetFactory.CreateRecordTarget(
			isGroup ? "group" : null,
			query: TextQueryFactory.CreateTextQuery(),
			isGroup: isGroup,
			noteOffset: 2));

		// Act
		viewModel.Receive(new OpenAtTargetMessage(ItemDtoFactory.CreateFileDto()));

		Dispatcher
			.UIThread
			.RunJobs();

		NoteView note = FindOpenNote(sut);

		string selectedText = note
			.GetNoteText()
			.SelectedText;

		window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		selectedText
			.Should()
			.Be("needle");

		note.IsNoteOpen
			.Should()
			.BeFalse();

		sut.GetControl<ScrollViewer>(RecordsScrollerName).IsFocused
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="EmbeddedEditorViewModelBase.Receive(OpenAtTargetMessage)" />: a record found in a collapsed group inside
	/// another one comes to the middle of the open list at once and stays there, while the groups open without their animation;
	/// the list takes the focus from elsewhere in the window.
	/// </summary>
	[AvaloniaTest]
	public async Task Receive_OpenAtTarget_Shows_A_Record_Of_Collapsed_Groups_In_The_Middle()
	{
		// Arrange
		FakeTimeProvider time = new();

		EditorTargetStore targets = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			IFileContentsWriter fileContentsWriter = Substitute.For<IFileContentsWriter>();

			// The outer group is the last one in the list, so until it has grown the list cannot scroll as far as the record.
			DatasetRecordBase[] records =
			[
				.. DatasetRecordFactory.CreateValueRecords(RecordCount),
				new RecordsGroup
				{
					Children =
					[
						.. DatasetRecordFactory.CreateValueRecords(10),
						new RecordsGroup
						{
							Children =
							[
								.. DatasetRecordFactory.CreateValueRecords(10),
								new ValueRecord
								{
									Value = "needle"
								},
								.. DatasetRecordFactory.CreateValueRecords(10)
							],
							IsExpanded = false
						}
					],
					IsExpanded = false
				}
			];

			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(records),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The dataset has no stored place yet.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns((string?)null);

			fileContentsWriter
				.WriteAsync(default, default, default!, default, default)
				.ReturnsForAnyArgs(new FileContentsWriting
				{
					Status = FileContentsWriteStatus.Written
				});

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder.RegisterInstance<IEditorTargets>(targets);

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder.RegisterInstance(fileContentsWriter);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ScrollViewer recordsScroller = sut.GetControl<ScrollViewer>(RecordsScrollerName);

		TextBox outside = new();

		DockPanel.SetDock(outside, Dock.Bottom);

		HeadlessWindow.Show(
			new DockPanel
			{
				Children =
				{
					outside,
					sut
				}
			},
			width: 400.0,
			height: 300.0);

		WaitUntilFollowed(time, viewModel);

		// The outer group shows collapsed, as only a group in view opens by an animation, once its view has settled.
		recordsScroller.ScrollToEnd();

		Dispatcher
			.UIThread
			.RunJobs();

		outside.Focus();

		targets.Set(viewModel.FileId, EditorTargetFactory.CreateRecordTarget(
			name: null,
			query: TextQueryFactory.CreateTextQuery()));

		// Act
		viewModel.Receive(new OpenAtTargetMessage(ItemDtoFactory.CreateFileDto()));

		double? middle = FindRowMiddle(recordsScroller, viewModel.SelectedRecord!);

		await WaitForGroupsAsync(viewModel, isExpanded: true);

		double? middleAfterAnimation = FindRowMiddle(recordsScroller, viewModel.SelectedRecord!);

		// Assert
		middle
			.Should()
			.BeApproximately(recordsScroller.Viewport.Height / 2.0, 1.0);

		middleAfterAnimation
			.Should()
			.Be(middle);

		recordsScroller.IsFocused
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: a change of the size of the list that keeps its place does not save the place.
	/// </summary>
	[AvaloniaTest]
	public async Task Resize_Does_Not_Save_The_Place()
	{
		// Arrange
		FakeTimeProvider time = new();

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(RecordCount)),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The dataset has no stored place yet.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns((string?)null);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		string? reported = null;

		viewModel.Initialize(EmbeddedEditorSetupFactory.CreateSetup(setEditorStateCallback: x => reported = x));

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		Window window = Show(sut);

		WaitUntilFollowed(time, viewModel);

		// Act
		window.Height = 250.0;

		time.RunJobsFor(PastThePause);

		// Assert
		reported
			.Should()
			.BeNull();

		await dbAccess
			.DidNotReceive()
			.UpdateFileEditorStateAsync(Arg.Any<Guid>(), Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: once the editor is closed, a scroll of the list is not saved.
	/// </summary>
	[AvaloniaTest]
	public async Task Scroll_Does_Not_Save_The_Place_After_The_Editor_Is_Closed()
	{
		// Arrange
		FakeTimeProvider time = new();

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(RecordCount)),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The dataset has no stored place yet.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns((string?)null);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		string? reported = null;

		viewModel.Initialize(EmbeddedEditorSetupFactory.CreateSetup(setEditorStateCallback: x => reported = x));

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ItemsControl recordsHost = sut.GetControl<ItemsControl>(RecordsHostName);

		ScrollViewer recordsScroller = sut.GetControl<ScrollViewer>(RecordsScrollerName);

		Show(sut);

		WaitUntilFollowed(time, viewModel);

		viewModel.Dispose();

		// Act
		ScrollToRecord(recordsHost, recordsScroller, ScrolledRecordIndex);

		time.RunJobsFor(PastThePause);

		// Assert
		reported
			.Should()
			.BeNull();

		await dbAccess
			.DidNotReceive()
			.UpdateFileEditorStateAsync(Arg.Any<Guid>(), Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: a scroll is not saved when the list is hidden before the pause after it ends, as
	/// on a quick switch of the tabs.
	/// </summary>
	[AvaloniaTest]
	public async Task Scroll_Is_Not_Saved_When_The_List_Is_Hidden_During_The_Pause()
	{
		// Arrange
		FakeTimeProvider time = new();

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(RecordCount)),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The dataset has no stored place yet.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns((string?)null);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		string? reported = null;

		viewModel.Initialize(EmbeddedEditorSetupFactory.CreateSetup(setEditorStateCallback: x => reported = x));

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ItemsControl recordsHost = sut.GetControl<ItemsControl>(RecordsHostName);

		ScrollViewer recordsScroller = sut.GetControl<ScrollViewer>(RecordsScrollerName);

		Window window = Show(sut);

		WaitUntilFollowed(time, viewModel);

		ScrollToRecord(recordsHost, recordsScroller, ScrolledRecordIndex);

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		window.Content = null;

		time.RunJobsFor(PastThePause);

		// Assert
		reported
			.Should()
			.BeNull();

		await dbAccess
			.DidNotReceive()
			.UpdateFileEditorStateAsync(Arg.Any<Guid>(), Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: in the read-only mode a scroll of the list reaches the file but is not saved.
	/// </summary>
	[AvaloniaTest]
	public async Task Scroll_Reports_The_Place_Without_Saving_It_In_The_ReadOnly_Mode()
	{
		// Arrange
		FakeTimeProvider time = new();

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(RecordCount)),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The dataset has no stored place yet.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns((string?)null);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		string? reported = null;

		viewModel.Initialize(EmbeddedEditorSetupFactory.CreateSetup(setEditorStateCallback: x => reported = x));

		viewModel.IsReadOnly = true;

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ItemsControl recordsHost = sut.GetControl<ItemsControl>(RecordsHostName);

		ScrollViewer recordsScroller = sut.GetControl<ScrollViewer>(RecordsScrollerName);

		Show(sut);

		WaitUntilFollowed(time, viewModel);

		// Act
		ScrollToRecord(recordsHost, recordsScroller, ScrolledRecordIndex);

		time.RunJobsFor(PastThePause);

		// Assert
		DatasetEditorState state = new SystemTextJsonSerializer().Deserialize<DatasetEditorState>(reported!);

		state.TopRecordIndex
			.Should()
			.Be(ScrolledRecordIndex);

		await dbAccess
			.DidNotReceive()
			.UpdateFileEditorStateAsync(Arg.Any<Guid>(), Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: shown again after it was hidden, the list still saves the place a scroll brings
	/// it to.
	/// </summary>
	[AvaloniaTest]
	public async Task Scroll_Saves_The_Place_After_The_List_Is_Shown_Again()
	{
		// Arrange
		FakeTimeProvider time = new();

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(RecordCount)),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The dataset has no stored place yet.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns((string?)null);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		string? reported = null;

		viewModel.Initialize(EmbeddedEditorSetupFactory.CreateSetup(
			fileId: Guid.NewGuid(),
			setEditorStateCallback: x => reported = x));

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ItemsControl recordsHost = sut.GetControl<ItemsControl>(RecordsHostName);

		ScrollViewer recordsScroller = sut.GetControl<ScrollViewer>(RecordsScrollerName);

		Window window = Show(sut);

		WaitUntilFollowed(time, viewModel);

		// A switch of the tabs takes the list off the window and brings it back.
		window.Content = null;

		Dispatcher
			.UIThread
			.RunJobs();

		window.Content = sut;

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		ScrollToRecord(recordsHost, recordsScroller, ScrolledRecordIndex);

		time.RunJobsFor(PastThePause);

		// Assert
		DatasetEditorState state = new SystemTextJsonSerializer().Deserialize<DatasetEditorState>(reported!);

		state.TopRecordIndex
			.Should()
			.Be(ScrolledRecordIndex);

		await dbAccess
			.Received(1)
			.UpdateFileEditorStateAsync(viewModel.FileId, reported!);
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: a dataset that opens without records still saves the place a scroll brings its
	/// list to once records are added.
	/// </summary>
	[AvaloniaTest]
	public async Task Scroll_Saves_The_Place_Of_A_Dataset_That_Opened_Empty()
	{
		// Arrange
		FakeTimeProvider time = new();

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		string? reported = null;

		viewModel.Initialize(EmbeddedEditorSetupFactory.CreateSetup(
			fileId: Guid.NewGuid(),
			setEditorStateCallback: x => reported = x));

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ItemsControl recordsHost = sut.GetControl<ItemsControl>(RecordsHostName);

		ScrollViewer recordsScroller = sut.GetControl<ScrollViewer>(RecordsScrollerName);

		Show(sut);

		time.RunJobsUntil(() => viewModel.IsInitialized);

		viewModel
			.Records
			.AddRange(DatasetRecordFactory.CreateValueRecords(RecordCount));

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		ScrollToRecord(recordsHost, recordsScroller, ScrolledRecordIndex);

		time.RunJobsFor(PastThePause);

		// Assert
		DatasetEditorState state = new SystemTextJsonSerializer().Deserialize<DatasetEditorState>(reported!);

		state.TopRecordIndex
			.Should()
			.Be(ScrolledRecordIndex);

		await dbAccess
			.Received(1)
			.UpdateFileEditorStateAsync(viewModel.FileId, reported!);
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: after a scroll of the list and a pause, the record at the top is saved, scrolled
	/// as far into it as it is, and the file gets the same state.
	/// </summary>
	[AvaloniaTest]
	public async Task Scroll_Saves_The_Record_At_The_Top()
	{
		// Arrange
		FakeTimeProvider time = new();

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(RecordCount)),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The dataset has no stored place yet.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns((string?)null);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		string? reported = null;

		viewModel.Initialize(EmbeddedEditorSetupFactory.CreateSetup(
			fileId: Guid.NewGuid(),
			setEditorStateCallback: x => reported = x));

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ItemsControl recordsHost = sut.GetControl<ItemsControl>(RecordsHostName);

		ScrollViewer recordsScroller = sut.GetControl<ScrollViewer>(RecordsScrollerName);

		Show(sut);

		WaitUntilFollowed(time, viewModel);

		// Act
		ScrollToRecord(recordsHost, recordsScroller, ScrolledRecordIndex);

		time.RunJobsFor(PastThePause);

		// Assert
		DatasetEditorState state = new SystemTextJsonSerializer().Deserialize<DatasetEditorState>(reported!);

		state.TopRecordIndex
			.Should()
			.Be(ScrolledRecordIndex);

		state.WithinRecordOffset
			.Should()
			.BeApproximately(WithinRecordOffset, 0.5);

		await dbAccess
			.Received(1)
			.UpdateFileEditorStateAsync(viewModel.FileId, reported!);
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: a scroll that comes back to the place saved last before the pause ends does not
	/// save anything.
	/// </summary>
	[AvaloniaTest]
	public async Task Scroll_Saves_The_Same_Place_Once()
	{
		// Arrange
		FakeTimeProvider time = new();

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(RecordCount)),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The dataset has no stored place yet.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns((string?)null);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		string? reported = null;

		viewModel.Initialize(EmbeddedEditorSetupFactory.CreateSetup(setEditorStateCallback: x => reported = x));

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ItemsControl recordsHost = sut.GetControl<ItemsControl>(RecordsHostName);

		ScrollViewer recordsScroller = sut.GetControl<ScrollViewer>(RecordsScrollerName);

		Show(sut);

		WaitUntilFollowed(time, viewModel);

		ScrollToRecord(recordsHost, recordsScroller, ScrolledRecordIndex);

		Vector place = recordsScroller.Offset;

		time.RunJobsFor(PastThePause);

		// Act
		recordsScroller.Offset = place + new Vector(0.0, 1.0);

		// One run of the jobs lays the move out, far within the pause on any machine, so only the place where the scroll
		// ends counts.
		Dispatcher
			.UIThread
			.RunJobs();

		recordsScroller.Offset = place;

		time.RunJobsFor(PastThePause);

		// Assert
		await dbAccess
			.Received(1)
			.UpdateFileEditorStateAsync(Arg.Any<Guid>(), Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="DatasetEditorView" />: once the list scrolls away from the selected record, the views it reuses for other
	/// records show no fill of the selection, and the record shows it again when the list comes back.
	/// </summary>
	[AvaloniaTest]
	public void Scroll_Shows_The_Fill_Only_On_The_Selected_Record()
	{
		// Arrange
		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(Enumerable.Repeat("Value", RecordCount))),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The dataset has no stored place yet.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns((string?)null);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel viewModel = mock.Create<DatasetEditorViewModel>();

		DatasetEditorView sut = new(viewModel);

		// The scroll of the records follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetControl<ScrollViewer>(RecordsScrollerName))
			.OfType<DatasetScrollBehavior>()
			.Single()
			.TimeProvider = time;

		ItemsControl recordsHost = sut.GetControl<ItemsControl>(RecordsHostName);

		ScrollViewer recordsScroller = sut.GetControl<ScrollViewer>(RecordsScrollerName);

		Window window = Show(sut);

		WaitUntilFollowed(time, viewModel);

		window.Click(window.CenterOf(FindText(recordsHost.ContainerFromIndex(0)!)));

		// Act
		ScrollToRecord(recordsHost, recordsScroller, RecordCount - 10);

		Dispatcher
			.UIThread
			.RunJobs();

		Control[] filledAway = [.. recordsHost
			.GetRealizedContainers()
			.Where(static x => x.IsVisible && FindRow(x).Classes.Contains(SelectedClass))];

		recordsScroller.Offset = default;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		filledAway
			.Should()
			.HaveCount(0);

		FindRow(recordsHost.ContainerFromIndex(0)!).Classes
			.Should()
			.Contain(SelectedClass);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Clicks <paramref name="button" /> with the left mouse button.
	/// </summary>
	private static void Click(Button button)
	{
		TopLevel
			.GetTopLevel(button)!
			.Click(button);
	}

	/// <summary>
	/// Returns the chevron in the header of the expander of a group, which expands and collapses the group.
	/// </summary>
	private static ToggleButton FindChevron(Expander expander)
	{
		return expander
			.GetVisualDescendants()
			.OfType<ToggleButton>()
			.First(static x => x.Content is MaterialIcon);
	}

	/// <summary>
	/// Returns the expander of the group with a name; <c>null</c> while the view does not show it.
	/// </summary>
	private static Expander? FindGroupExpander(DatasetEditorView view, string name)
	{
		return view
			.GetVisualDescendants()
			.OfType<Expander>()
			.FirstOrDefault(x => x.DataContext is RecordsGroup group && group.Name == name);
	}

	/// <summary>
	/// Returns the only note open in the view.
	/// </summary>
	private static NoteView FindOpenNote(DatasetEditorView view)
	{
		return view
			.GetVisualDescendants()
			.OfType<NoteView>()
			.Single(static x => x.IsNoteOpen);
	}

	/// <summary>
	/// Distance from the top of <paramref name="recordsScroller" /> to the bottom edge of <paramref name="record" />, at the
	/// root or in a group; <c>null</c> while the list does not show the record.
	/// </summary>
	private static double? FindRecordBottom(ScrollViewer recordsScroller, DatasetRecordBase record)
	{
		Control? view = recordsScroller
			.GetVisualDescendants()
			.OfType<ItemsControl>()
			.Select(x => x.ContainerFromItem(record))
			.FirstOrDefault(static x => x is not null);

		return view?.TranslatePoint(default, recordsScroller)?.Y + view?.Bounds.Height;
	}

	/// <summary>
	/// Distance from the top of <paramref name="recordsScroller" /> to the top edge of the record at
	/// <paramref name="index" />; <c>null</c> while the list does not show the record.
	/// </summary>
	private static double? FindRecordTop(
		ItemsControl recordsHost,
		ScrollViewer recordsScroller,
		int index)
	{
		return recordsHost
			.ContainerFromIndex(index)?
			.TranslatePoint(default, recordsScroller)?
			.Y;
	}

	/// <summary>
	/// Returns the first row of a record inside <paramref name="root" />: the row of a record, or the header of a group.
	/// </summary>
	private static Grid FindRow(Visual root)
	{
		return root
			.GetVisualDescendants()
			.OfType<Grid>()
			.First(static x => x.Classes.Contains(RecordRowClass));
	}

	/// <summary>
	/// Distance from the top of <paramref name="recordsScroller" /> to the middle of the row of <paramref name="record" />, at the
	/// root or in a group; <c>null</c> while the list does not show the record.
	/// </summary>
	private static double? FindRowMiddle(ScrollViewer recordsScroller, DatasetRecordBase record)
	{
		Grid? row = recordsScroller
			.GetVisualDescendants()
			.OfType<Grid>()
			.FirstOrDefault(x => x.Classes.Contains(RecordRowClass) && x.DataContext == record);

		return row?.TranslatePoint(default, recordsScroller)?.Y + (row?.Bounds.Height / 2.0);
	}

	/// <summary>
	/// Returns the first shown text inside <paramref name="root" />: the text of a record, or the name of a group.
	/// </summary>
	private static TextBlock FindText(Visual root)
	{
		return root
			.GetVisualDescendants()
			.OfType<TextBlock>()
			.First(static x => x.IsEffectivelyVisible);
	}

	/// <summary>
	/// Returns the name of <paramref name="control" /> for UI Automation.
	/// </summary>
	private static string? GetAutomationName(Control control)
	{
		return ControlAutomationPeer
			.CreatePeerForElement(control)
			.GetName();
	}

	/// <summary>
	/// Every input of <see cref="NoteInputCases.All" /> inside the note of each kind of record: a key and a value, a value and
	/// a group.
	/// </summary>
	private static IEnumerable<TestCaseData> RecordNoteInputCases()
	{
		DatasetRecordBase[] records =
		[
			new KeyValueRecord
			{
				Key = "Key",
				Note = "Note",
				Value = "Value"
			},
			new ValueRecord
			{
				Note = "Note",
				Value = "Value"
			},
			new RecordsGroup
			{
				Children =
				[
					new ValueRecord
					{
						Value = "Inside"
					}
				],
				Name = "Group",
				Note = "Note"
			}
		];

		return records.SelectMany(static record => NoteInputCases
			.All
			.Select(x => new TestCaseData(record, x.Arguments[0], x.Arguments[1])));
	}

	/// <summary>
	/// Scrolls the list from where it is, so that the record at <paramref name="index" /> comes to the top,
	/// <paramref name="withinRecordOffset" /> into it.
	/// </summary>
	private static void ScrollToRecord(
		ItemsControl recordsHost,
		ScrollViewer recordsScroller,
		int index,
		double withinRecordOffset = WithinRecordOffset)
	{
		recordsHost.ScrollIntoView(index);

		double top = FindRecordTop(recordsHost, recordsScroller, index) ?? throw new InvalidOperationException();

		recordsScroller.Offset += new Vector(0.0, top + withinRecordOffset);
	}

	/// <summary>
	/// Shows <paramref name="view" /> in a window too short to hold all the records.
	/// </summary>
	private static Window Show(DatasetEditorView view)
	{
		Window window = new()
		{
			Content = view,
			Height = 300.0,
			Width = 400.0
		};

		window.Show();

		return window;
	}

	/// <summary>
	/// Runs the jobs of the UI thread until every group of <paramref name="viewModel" /> is expanded as
	/// <paramref name="isExpanded" /> says, then runs frames until the expanders end their change of height.
	/// </summary>
	private static async Task WaitForGroupsAsync(DatasetEditorViewModel viewModel, bool isExpanded)
	{
		// The groups change one after another from the thread pool, which the clock of the test does not drive.
		await Dispatcher
			.UIThread
			.RunJobsUntilAsync(() => viewModel.Records.OfType<RecordsGroup>().All(x => x.IsExpanded == isExpanded));

		// The expanders change their height over frames of the render clock, which follows real time: a frame forced in a
		// headless test moves an animation only by the time passed since the last one.
		Stopwatch watch = Stopwatch.StartNew();

		bool HasAnimationTimePassed()
		{
			AvaloniaHeadlessPlatform.ForceRenderTimerTick();

			return watch.Elapsed > AnimationTime;
		}

		await Dispatcher
			.UIThread
			.RunJobsUntilAsync(HasAnimationTimePassed);
	}

	/// <summary>
	/// Runs the jobs of the UI thread until the records are read and the list follows its scroll.
	/// </summary>
	private static void WaitUntilFollowed(FakeTimeProvider time, DatasetEditorViewModel viewModel)
	{
		time.RunJobsUntil(() => viewModel.IsInitialized);

		// The list follows its scroll from a job posted once it has its place.
		Dispatcher
			.UIThread
			.RunJobs();
	}
	#endregion
}
