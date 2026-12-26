using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.DatasetRecords.Messages;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.UI.Behaviors.DragAndDrop;
using DataOrganizer.UI.Dto;
using DataOrganizer.UI.UnitTests.TestHelpers;
using Microsoft.Extensions.Time.Testing;
using System;

namespace DataOrganizer.UI.UnitTests.Behaviors.DragAndDrop;

/// <summary>
/// Tests of <see cref="DatasetAutoScrollOnDragBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class DatasetAutoScrollOnDragBehaviorTests
{
	#region Data
	/// <summary>
	/// Distance of a point at an edge of the list from that edge, well inside the edge zone.
	/// </summary>
	private const double EdgeInset = 5.0;

	/// <summary>
	/// Offset the list starts at, with room to scroll either way.
	/// </summary>
	private const double StartOffset = 500.0;

	/// <summary>
	/// Height of the list.
	/// </summary>
	private const double ViewportHeight = 200.0;

	/// <summary>
	/// Time of a few steps of the scroll.
	/// </summary>
	private static readonly TimeSpan FewSteps = TimeSpan.FromSeconds(0.3);
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="DatasetAutoScrollOnDragBehavior" />: a record dragged from the middle of the list to an edge scrolls the
	/// list toward that edge.
	/// </summary>
	[AvaloniaTest]
	public void DragOver_Coming_To_An_Edge_Scrolls_The_List([Values] bool toEnd)
	{
		// Arrange
		FakeTimeProvider time = new();

		ScrollViewer scrollViewer = new()
		{
			Content = new Border
			{
				Height = 2000.0
			}
		};

		// The steps of the scroll follow the clock of the test.
		DatasetAutoScrollOnDragBehavior sut = new()
		{
			RunTimer = (tick, interval) => time.CreateTimer(_ => tick(), null, interval, interval)
		};

		Interaction
			.GetBehaviors(scrollViewer)
			.Add(sut);

		Show(scrollViewer);

		scrollViewer.Offset = new Vector(0.0, StartOffset);

		using DataTransfer data = new();

		data.Add(DataTransferItem.Create(DatasetRecordDragBehavior.RecordFormat, new DatasetRecordDrag
		{
			Record = new ValueRecord()
		}));

		DragOver(scrollViewer, data, ViewportHeight / 2.0);

		// Act
		DragOver(scrollViewer, data, toEnd ? ViewportHeight - EdgeInset : EdgeInset);

		time.RunJobsFor(FewSteps);

		// Assert
		double moved = scrollViewer.Offset.Y - StartOffset;

		(toEnd ? moved : -moved)
			.Should()
			.BePositive();
	}

	/// <summary>
	/// <see cref="DatasetAutoScrollOnDragBehavior" />: a record drag that starts at an edge of the list, as a drag of the
	/// record at the top does, leaves the list in place until the pointer leaves the edge, also after another drag.
	/// </summary>
	[AvaloniaTest]
	public void DragOver_Started_At_An_Edge_Leaves_The_List_In_Place([Values] bool toEnd, [Values] bool isAfterAnotherDrag)
	{
		// Arrange
		FakeTimeProvider time = new();

		ScrollViewer scrollViewer = new()
		{
			Content = new Border
			{
				Height = 2000.0
			}
		};

		// The steps of the scroll follow the clock of the test.
		DatasetAutoScrollOnDragBehavior sut = new()
		{
			RunTimer = (tick, interval) => time.CreateTimer(_ => tick(), null, interval, interval)
		};

		Interaction
			.GetBehaviors(scrollViewer)
			.Add(sut);

		Show(scrollViewer);

		scrollViewer.Offset = new Vector(0.0, StartOffset);

		using DataTransfer data = new();

		data.Add(DataTransferItem.Create(DatasetRecordDragBehavior.RecordFormat, new DatasetRecordDrag
		{
			Record = new ValueRecord()
		}));

		// A drag that passed the middle of the list and ended there.
		if (isAfterAnotherDrag)
		{
			DragOver(scrollViewer, data, ViewportHeight / 2.0);

			WeakReferenceMessenger
				.Default
				.Send(new DatasetRecordDragEndedMessage());
		}

		// Act
		DragOver(scrollViewer, data, toEnd ? ViewportHeight - EdgeInset : EdgeInset);

		time.RunJobsFor(FewSteps);

		// Assert
		scrollViewer.Offset.Y
			.Should()
			.Be(StartOffset);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Raises the drag-over event of <paramref name="data" /> on <paramref name="scrollViewer" />, <paramref name="y" /> below
	/// its top.
	/// </summary>
	private static void DragOver(
		ScrollViewer scrollViewer,
		DataTransfer data,
		double y)
	{
		scrollViewer.RaiseEvent(new DragEventArgs(
			DragDrop.DragOverEvent,
			data,
			scrollViewer,
			new Point(50.0, y),
			KeyModifiers.None));
	}

	/// <summary>
	/// Shows <paramref name="scrollViewer" /> in a window of the height of the list, and lets it load.
	/// </summary>
	private static Window Show(ScrollViewer scrollViewer)
	{
		return HeadlessWindow.Show(
			scrollViewer,
			width: 300.0,
			height: ViewportHeight);
	}
	#endregion
}
