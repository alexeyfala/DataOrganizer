using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless.NUnit;
using Avalonia.Layout;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using DataOrganizer.Documents.DatasetRecords.Dto;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.UI.Behaviors;
using DataOrganizer.UI.Controls.Virtualization;
using DataOrganizer.UI.UnitTests.TestHelpers;
using DataOrganizer.UI.UnitTests.TestHelpers.Factories;
using Microsoft.Extensions.Time.Testing;
using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Behaviors;

/// <summary>
/// Tests of <see cref="DatasetScrollBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class DatasetScrollBehaviorTests
{
	#region Data
	/// <summary>
	/// Number of the records in the list.
	/// </summary>
	private const int RecordCount = 50;

	/// <summary>
	/// Index of the record at the top; it is high enough to be the only record near the top edge of the list.
	/// </summary>
	private const int TopRecordIndex = 33;

	/// <summary>
	/// Distance from the top edge of the record at the top to the top of the list.
	/// </summary>
	private const double WithinRecordOffset = 10.0;

	/// <summary>
	/// Heights of the records, five different ones in turn, written as their values.
	/// </summary>
	private static readonly string[] Heights =
	[
		.. Enumerable
			.Range(0, RecordCount)
			.Select(static x => (20 + (15 * (x % 5))).ToString(CultureInfo.InvariantCulture))
	];

	/// <summary>
	/// Time longer than the pause after which a scroll is reported.
	/// </summary>
	private static readonly TimeSpan PastThePause = TimeSpan.FromSeconds(1.0);

	/// <summary>
	/// Panel of the list, the one of the app.
	/// </summary>
	private static readonly FuncTemplate<Panel?> RecordsPanel = new(static () => new HeightCachingVirtualizingPanel());

	/// <summary>
	/// Template that shows a record as high as its value says.
	/// </summary>
	private static readonly FuncDataTemplate<ValueRecord> RecordTemplate = new(static (_, _) =>
	{
		Border border = new();

		border.Bind(Layoutable.HeightProperty, new ReflectionBinding(nameof(ValueRecord.Value)));

		return border;
	});
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="StyledElementBehavior.Detach" />: a behavior taken off the list no longer reports its scroll.
	/// </summary>
	[AvaloniaTest]
	public void Detach_Stops_Reporting_The_Scroll()
	{
		// Arrange
		FakeTimeProvider time = new();

		ScrollViewer scrollViewer = new()
		{
			Content = new ItemsControl
			{
				ItemsPanel = RecordsPanel,
				ItemsSource = DatasetRecordFactory.CreateValueRecords(Heights),
				ItemTemplate = RecordTemplate
			}
		};

		DatasetScrollBehavior sut = new()
		{
			TimeProvider = time
		};

		Interaction
			.GetBehaviors(scrollViewer)
			.Add(sut);

		Show(scrollViewer);

		sut.IsEnabled = true;

		time.RunJobsFor(PastThePause);

		// Act
		Interaction
			.GetBehaviors(scrollViewer)
			.Remove(sut);

		ScrollToRecord(scrollViewer, TopRecordIndex);

		time.RunJobsFor(PastThePause);

		// Assert
		sut.ViewState
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="StyledElementBehavior.IsEnabled" />: the record of <see cref="DatasetScrollBehavior.ViewState" />, now no
	/// higher than the offset into it, as a group collapsed since, comes back with its start at the top.
	/// </summary>
	[AvaloniaTest]
	public void IsEnabled_Brings_Back_The_Start_Of_A_Record_No_Higher_Than_Its_Offset(
		[Values(65.0, 100.0)] double withinRecordOffset)
	{
		// Arrange
		FakeTimeProvider time = new();

		ScrollViewer scrollViewer = new()
		{
			Content = new ItemsControl
			{
				ItemsPanel = RecordsPanel,
				ItemsSource = DatasetRecordFactory.CreateValueRecords(Heights),
				ItemTemplate = RecordTemplate
			}
		};

		// The record at the top is 65 high.
		DatasetScrollBehavior sut = new()
		{
			TimeProvider = time,
			ViewState = new DatasetEditorState
			{
				TopRecordIndex = TopRecordIndex,
				WithinRecordOffset = withinRecordOffset
			}
		};

		Interaction
			.GetBehaviors(scrollViewer)
			.Add(sut);

		Show(scrollViewer);

		// Act
		sut.IsEnabled = true;

		// Assert
		FindRecordTop(scrollViewer, TopRecordIndex)
			.Should()
			.BeApproximately(0.0, 0.5);
	}

	/// <summary>
	/// <see cref="StyledElementBehavior.IsEnabled" />: once enabled, the behavior brings the record of
	/// <see cref="DatasetScrollBehavior.ViewState" /> back to the top at once, scrolled as far into it as it was, among
	/// records of different heights.
	/// </summary>
	[AvaloniaTest]
	public void IsEnabled_Brings_Back_The_View_State()
	{
		// Arrange
		FakeTimeProvider time = new();

		ScrollViewer scrollViewer = new()
		{
			Content = new ItemsControl
			{
				ItemsPanel = RecordsPanel,
				ItemsSource = DatasetRecordFactory.CreateValueRecords(Heights),
				ItemTemplate = RecordTemplate
			}
		};

		DatasetScrollBehavior sut = new()
		{
			TimeProvider = time,
			ViewState = new DatasetEditorState
			{
				TopRecordIndex = TopRecordIndex,
				WithinRecordOffset = WithinRecordOffset
			}
		};

		Interaction
			.GetBehaviors(scrollViewer)
			.Add(sut);

		Show(scrollViewer);

		// Act
		sut.IsEnabled = true;

		// Assert
		FindRecordTop(scrollViewer, TopRecordIndex)
			.Should()
			.BeApproximately(-WithinRecordOffset, 0.5);
	}

	/// <summary>
	/// <see cref="StyledElementBehavior.IsEnabled" />: the record of <see cref="DatasetScrollBehavior.ViewState" /> just
	/// above the end of the list comes to its place, though the list corrects its estimated end on the way and the first
	/// move falls short.
	/// </summary>
	[AvaloniaTest]
	public void IsEnabled_Brings_Back_The_View_State_Near_The_End()
	{
		// Arrange
		FakeTimeProvider time = new();

		// A record 35 high above three records 195 high in all: at the top, 25 into it, it leaves 5 of the list unshown.
		const int index = RecordCount - 4;

		const double withinRecordOffset = 25.0;

		ScrollViewer scrollViewer = new()
		{
			Content = new ItemsControl
			{
				ItemsPanel = RecordsPanel,
				ItemsSource = DatasetRecordFactory.CreateValueRecords(Heights),
				ItemTemplate = RecordTemplate
			}
		};

		DatasetScrollBehavior sut = new()
		{
			TimeProvider = time,
			ViewState = new DatasetEditorState
			{
				TopRecordIndex = index,
				WithinRecordOffset = withinRecordOffset
			}
		};

		Interaction
			.GetBehaviors(scrollViewer)
			.Add(sut);

		Show(scrollViewer);

		// Act
		sut.IsEnabled = true;

		// Assert
		FindRecordTop(scrollViewer, index)
			.Should()
			.BeApproximately(-withinRecordOffset, 0.5);
	}

	/// <summary>
	/// <see cref="StyledElementBehavior.IsEnabled" />: enabled as the records come, before a layout pass has laid them
	/// out, the behavior brings <see cref="DatasetScrollBehavior.ViewState" /> back at once.
	/// </summary>
	[AvaloniaTest]
	public void IsEnabled_Brings_Back_The_View_State_Once_The_Records_Are_Laid_Out()
	{
		// Arrange
		FakeTimeProvider time = new();

		ItemsControl list = new()
		{
			ItemsPanel = RecordsPanel,
			ItemTemplate = RecordTemplate
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		DatasetScrollBehavior sut = new()
		{
			TimeProvider = time,
			ViewState = new DatasetEditorState
			{
				TopRecordIndex = TopRecordIndex,
				WithinRecordOffset = WithinRecordOffset
			}
		};

		Interaction
			.GetBehaviors(scrollViewer)
			.Add(sut);

		Show(scrollViewer);

		// Act
		list.ItemsSource = DatasetRecordFactory.CreateValueRecords(Heights);

		sut.IsEnabled = true;

		// Assert
		FindRecordTop(scrollViewer, TopRecordIndex)
			.Should()
			.BeApproximately(-WithinRecordOffset, 0.5);
	}

	/// <summary>
	/// <see cref="StyledElementBehavior.IsEnabled" />: a record before the start of the list is not looked for, and the
	/// behavior follows the scroll.
	/// </summary>
	[AvaloniaTest]
	public void IsEnabled_Follows_The_Scroll_After_A_Record_Before_The_List()
	{
		// Arrange
		FakeTimeProvider time = new();

		ScrollViewer scrollViewer = new()
		{
			Content = new ItemsControl
			{
				ItemsPanel = RecordsPanel,
				ItemsSource = DatasetRecordFactory.CreateValueRecords(Heights),
				ItemTemplate = RecordTemplate
			}
		};

		DatasetScrollBehavior sut = new()
		{
			TimeProvider = time,
			ViewState = new DatasetEditorState
			{
				TopRecordIndex = -1,
				WithinRecordOffset = WithinRecordOffset
			}
		};

		Interaction
			.GetBehaviors(scrollViewer)
			.Add(sut);

		Show(scrollViewer);

		// Act
		sut.IsEnabled = true;

		time.RunJobsFor(PastThePause);

		ScrollToRecord(scrollViewer, TopRecordIndex);

		time.RunJobsFor(PastThePause);

		// Assert
		sut.ViewState
			.Should()
			.Be(new DatasetEditorState
			{
				TopRecordIndex = TopRecordIndex,
				WithinRecordOffset = WithinRecordOffset
			});
	}

	/// <summary>
	/// <see cref="StyledElementBehavior.IsEnabled" />: a record too near the end to come to the top brings the list to its
	/// end, and the behavior follows the scroll afterwards.
	/// </summary>
	[AvaloniaTest]
	public void IsEnabled_Follows_The_Scroll_After_A_Record_Near_The_End()
	{
		// Arrange
		FakeTimeProvider time = new();

		ScrollViewer scrollViewer = new()
		{
			Content = new ItemsControl
			{
				ItemsPanel = RecordsPanel,
				ItemsSource = DatasetRecordFactory.CreateValueRecords(Heights),
				ItemTemplate = RecordTemplate
			}
		};

		DatasetScrollBehavior sut = new()
		{
			TimeProvider = time,
			ViewState = new DatasetEditorState
			{
				TopRecordIndex = RecordCount - 2,
				WithinRecordOffset = 0.0
			}
		};

		Interaction
			.GetBehaviors(scrollViewer)
			.Add(sut);

		Show(scrollViewer);

		// Act
		sut.IsEnabled = true;

		double end = scrollViewer.Extent.Height - scrollViewer.Viewport.Height;

		double offset = scrollViewer
			.Offset
			.Y;

		time.RunJobsFor(PastThePause);

		ScrollToRecord(scrollViewer, TopRecordIndex);

		time.RunJobsFor(PastThePause);

		// Assert
		offset
			.Should()
			.BeApproximately(end, 0.5);

		sut.ViewState
			.Should()
			.Be(new DatasetEditorState
			{
				TopRecordIndex = TopRecordIndex,
				WithinRecordOffset = WithinRecordOffset
			});
	}

	/// <summary>
	/// <see cref="StyledElementBehavior.IsEnabled" />: until it is enabled, the behavior does not report the scroll.
	/// </summary>
	[AvaloniaTest]
	public void IsEnabled_Is_Off_Until_It_Is_Set()
	{
		// Arrange
		FakeTimeProvider time = new();

		ScrollViewer scrollViewer = new()
		{
			Content = new ItemsControl
			{
				ItemsPanel = RecordsPanel,
				ItemsSource = DatasetRecordFactory.CreateValueRecords(Heights),
				ItemTemplate = RecordTemplate
			}
		};

		DatasetScrollBehavior sut = new()
		{
			TimeProvider = time
		};

		Interaction
			.GetBehaviors(scrollViewer)
			.Add(sut);

		Show(scrollViewer);

		time.RunJobsFor(PastThePause);

		// Act
		ScrollToRecord(scrollViewer, TopRecordIndex);

		time.RunJobsFor(PastThePause);

		// Assert
		sut.ViewState
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="StyledElementBehavior.IsEnabled" />: a list that cannot build the record of
	/// <see cref="DatasetScrollBehavior.ViewState" />, as a hidden one, stays at its top, also once it is shown.
	/// </summary>
	[AvaloniaTest]
	public void IsEnabled_Leaves_A_List_That_Builds_No_Records_At_Its_Top()
	{
		// Arrange
		FakeTimeProvider time = new();

		ItemsControl list = new()
		{
			IsVisible = false,
			ItemsPanel = RecordsPanel,
			ItemsSource = DatasetRecordFactory.CreateValueRecords(Heights),
			ItemTemplate = RecordTemplate
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		DatasetScrollBehavior sut = new()
		{
			TimeProvider = time,
			ViewState = new DatasetEditorState
			{
				TopRecordIndex = TopRecordIndex,
				WithinRecordOffset = WithinRecordOffset
			}
		};

		Interaction
			.GetBehaviors(scrollViewer)
			.Add(sut);

		Show(scrollViewer);

		// Act
		sut.IsEnabled = true;

		list.IsVisible = true;

		time.RunJobsFor(PastThePause);

		// Assert
		scrollViewer.Offset.Y
			.Should()
			.Be(0.0);
	}

	/// <summary>
	/// <see cref="StyledElementBehavior.IsEnabled" />: a list without <see cref="DatasetScrollBehavior.ViewState" /> stays at
	/// its top, and no place is reported for it.
	/// </summary>
	[AvaloniaTest]
	public void IsEnabled_Leaves_A_List_Without_A_View_State_At_Its_Top()
	{
		// Arrange
		FakeTimeProvider time = new();

		ScrollViewer scrollViewer = new()
		{
			Content = new ItemsControl
			{
				ItemsPanel = RecordsPanel,
				ItemsSource = DatasetRecordFactory.CreateValueRecords(Heights),
				ItemTemplate = RecordTemplate
			}
		};

		DatasetScrollBehavior sut = new()
		{
			TimeProvider = time
		};

		Interaction
			.GetBehaviors(scrollViewer)
			.Add(sut);

		Show(scrollViewer);

		// Act
		sut.IsEnabled = true;

		time.RunJobsFor(PastThePause);

		// Assert
		scrollViewer.Offset.Y
			.Should()
			.Be(0.0);

		sut.ViewState
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="StyledElementBehavior.IsEnabled" />: a record beyond the end of the list is not looked for, and the list
	/// stays at its top.
	/// </summary>
	[AvaloniaTest]
	public void IsEnabled_Leaves_The_List_For_A_Record_Beyond_It()
	{
		// Arrange
		FakeTimeProvider time = new();

		ScrollViewer scrollViewer = new()
		{
			Content = new ItemsControl
			{
				ItemsPanel = RecordsPanel,
				ItemsSource = DatasetRecordFactory.CreateValueRecords(Heights),
				ItemTemplate = RecordTemplate
			}
		};

		DatasetScrollBehavior sut = new()
		{
			TimeProvider = time,
			ViewState = new DatasetEditorState
			{
				TopRecordIndex = RecordCount,
				WithinRecordOffset = WithinRecordOffset
			}
		};

		Interaction
			.GetBehaviors(scrollViewer)
			.Add(sut);

		Show(scrollViewer);

		// Act
		sut.IsEnabled = true;

		// Assert
		scrollViewer.Offset.Y
			.Should()
			.Be(0.0);
	}

	/// <summary>
	/// <see cref="StyledElementBehavior.IsEnabled" />: a record too near the end to come to the top brings the list to its
	/// end, and <see cref="DatasetScrollBehavior.ViewState" /> stays as it was, since nobody scrolled the list.
	/// </summary>
	[AvaloniaTest]
	public void IsEnabled_Leaves_The_View_State_Of_A_Record_Near_The_End()
	{
		// Arrange
		DatasetEditorState state = new()
		{
			TopRecordIndex = RecordCount - 2,
			WithinRecordOffset = 0.0
		};

		FakeTimeProvider time = new();

		ScrollViewer scrollViewer = new()
		{
			Content = new ItemsControl
			{
				ItemsPanel = RecordsPanel,
				ItemsSource = DatasetRecordFactory.CreateValueRecords(Heights),
				ItemTemplate = RecordTemplate
			}
		};

		DatasetScrollBehavior sut = new()
		{
			TimeProvider = time,
			ViewState = state
		};

		Interaction
			.GetBehaviors(scrollViewer)
			.Add(sut);

		Show(scrollViewer);

		// Act
		sut.IsEnabled = true;

		time.RunJobsFor(PastThePause);

		// Assert
		sut.ViewState
			.Should()
			.Be(state);
	}

	/// <summary>
	/// <see cref="StyledElementBehavior.IsEnabled" />: turned off, the behavior no longer reports the scroll.
	/// </summary>
	[AvaloniaTest]
	public void IsEnabled_Off_Stops_Reporting_The_Scroll()
	{
		// Arrange
		FakeTimeProvider time = new();

		ScrollViewer scrollViewer = new()
		{
			Content = new ItemsControl
			{
				ItemsPanel = RecordsPanel,
				ItemsSource = DatasetRecordFactory.CreateValueRecords(Heights),
				ItemTemplate = RecordTemplate
			}
		};

		DatasetScrollBehavior sut = new()
		{
			TimeProvider = time
		};

		Interaction
			.GetBehaviors(scrollViewer)
			.Add(sut);

		Show(scrollViewer);

		sut.IsEnabled = true;

		time.RunJobsFor(PastThePause);

		// Act
		sut.IsEnabled = false;

		ScrollToRecord(scrollViewer, TopRecordIndex);

		time.RunJobsFor(PastThePause);

		// Assert
		sut.ViewState
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="StyledElementBehavior.IsEnabled" />: enabled before the list is shown, the behavior brings
	/// <see cref="DatasetScrollBehavior.ViewState" /> back as soon as it is.
	/// </summary>
	[AvaloniaTest]
	public void IsEnabled_Waits_Until_The_List_Is_Shown()
	{
		// Arrange
		FakeTimeProvider time = new();

		ScrollViewer scrollViewer = new()
		{
			Content = new ItemsControl
			{
				ItemsPanel = RecordsPanel,
				ItemsSource = DatasetRecordFactory.CreateValueRecords(Heights),
				ItemTemplate = RecordTemplate
			}
		};

		DatasetScrollBehavior sut = new()
		{
			TimeProvider = time,
			ViewState = new DatasetEditorState
			{
				TopRecordIndex = TopRecordIndex,
				WithinRecordOffset = WithinRecordOffset
			}
		};

		Interaction
			.GetBehaviors(scrollViewer)
			.Add(sut);

		sut.IsEnabled = true;

		// Act
		Show(scrollViewer);

		// Assert
		FindRecordTop(scrollViewer, TopRecordIndex)
			.Should()
			.BeApproximately(-WithinRecordOffset, 0.5);
	}

	/// <summary>
	/// <see cref="DatasetScrollBehavior" />: a scroll whose last change is a layout that keeps the offset, as when a record is
	/// added at the end, still reports the record at the top after the pause.
	/// </summary>
	[AvaloniaTest]
	public void Scroll_Ended_By_A_Layout_Reports_The_Record_At_The_Top()
	{
		// Arrange
		FakeTimeProvider time = new();

		ObservableCollection<DatasetRecordBase> records = [.. DatasetRecordFactory.CreateValueRecords(Heights)];

		ScrollViewer scrollViewer = new()
		{
			Content = new ItemsControl
			{
				ItemsPanel = RecordsPanel,
				ItemsSource = records,
				ItemTemplate = RecordTemplate
			}
		};

		DatasetScrollBehavior sut = new()
		{
			TimeProvider = time
		};

		Interaction
			.GetBehaviors(scrollViewer)
			.Add(sut);

		Show(scrollViewer);

		sut.IsEnabled = true;

		time.RunJobsFor(PastThePause);

		// Act
		ScrollToRecord(scrollViewer, TopRecordIndex);

		// Only the extent of the list changes. A record that grew would also change the estimated height of the records not
		// built yet, and the list would keep the top one in place by a scroll.
		records.Add(new ValueRecord());

		scrollViewer.UpdateLayout();

		time.RunJobsFor(PastThePause);

		// Assert
		sut.ViewState
			.Should()
			.Be(new DatasetEditorState
			{
				TopRecordIndex = TopRecordIndex,
				WithinRecordOffset = WithinRecordOffset
			});
	}

	/// <summary>
	/// <see cref="DatasetScrollBehavior" />: a record whose top edge is right at the top of the list is reported scrolled
	/// 0 into, not -0.
	/// </summary>
	[AvaloniaTest]
	public void Scroll_Reports_A_Record_At_The_Very_Top_Scrolled_0_Into()
	{
		// Arrange
		FakeTimeProvider time = new();

		ScrollViewer scrollViewer = new()
		{
			Content = new ItemsControl
			{
				ItemsPanel = RecordsPanel,
				ItemsSource = DatasetRecordFactory.CreateValueRecords(Heights),
				ItemTemplate = RecordTemplate
			}
		};

		DatasetScrollBehavior sut = new()
		{
			TimeProvider = time
		};

		Interaction
			.GetBehaviors(scrollViewer)
			.Add(sut);

		Show(scrollViewer);

		sut.IsEnabled = true;

		time.RunJobsFor(PastThePause);

		// Act
		ScrollToRecord(scrollViewer, TopRecordIndex, withinRecordOffset: 0.0);

		time.RunJobsFor(PastThePause);

		// Assert
		sut.ViewState
			.Should()
			.Be(new DatasetEditorState
			{
				TopRecordIndex = TopRecordIndex,
				WithinRecordOffset = 0.0
			});

		double.IsNegative(sut.ViewState!.Value.WithinRecordOffset)
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="DatasetScrollBehavior" />: after a scroll and a pause, the record at the top is reported, scrolled as far
	/// into it as it is.
	/// </summary>
	[AvaloniaTest]
	public void Scroll_Reports_The_Record_At_The_Top()
	{
		// Arrange
		FakeTimeProvider time = new();

		ScrollViewer scrollViewer = new()
		{
			Content = new ItemsControl
			{
				ItemsPanel = RecordsPanel,
				ItemsSource = DatasetRecordFactory.CreateValueRecords(Heights),
				ItemTemplate = RecordTemplate
			}
		};

		DatasetScrollBehavior sut = new()
		{
			TimeProvider = time
		};

		Interaction
			.GetBehaviors(scrollViewer)
			.Add(sut);

		Show(scrollViewer);

		sut.IsEnabled = true;

		time.RunJobsFor(PastThePause);

		// Act
		ScrollToRecord(scrollViewer, TopRecordIndex);

		time.RunJobsFor(PastThePause);

		// Assert
		sut.ViewState
			.Should()
			.Be(new DatasetEditorState
			{
				TopRecordIndex = TopRecordIndex,
				WithinRecordOffset = WithinRecordOffset
			});
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Distance from the top of <paramref name="scrollViewer" /> to the top edge of the record at <paramref name="index" />;
	/// <c>null</c> while the list does not show the record.
	/// </summary>
	private static double? FindRecordTop(ScrollViewer scrollViewer, int index)
	{
		return ((ItemsControl)scrollViewer.Content!)
			.ContainerFromIndex(index)?
			.TranslatePoint(default, scrollViewer)?
			.Y;
	}

	/// <summary>
	/// Scrolls <paramref name="scrollViewer" /> from where it is, so that the record at <paramref name="index" /> comes to
	/// the top, <paramref name="withinRecordOffset" /> into it.
	/// </summary>
	private static void ScrollToRecord(ScrollViewer scrollViewer, int index, double withinRecordOffset = WithinRecordOffset)
	{
		((ItemsControl)scrollViewer.Content!).ScrollIntoView(index);

		double top = FindRecordTop(scrollViewer, index) ?? throw new InvalidOperationException();

		scrollViewer.Offset += new Vector(0.0, top + withinRecordOffset);

		scrollViewer.UpdateLayout();
	}

	/// <summary>
	/// Shows <paramref name="scrollViewer" /> in a window too short to hold all the records, and lets it load.
	/// </summary>
	private static Window Show(ScrollViewer scrollViewer)
	{
		return HeadlessWindow.Show(
			scrollViewer,
			width: 300.0,
			height: 200.0);
	}
	#endregion
}
