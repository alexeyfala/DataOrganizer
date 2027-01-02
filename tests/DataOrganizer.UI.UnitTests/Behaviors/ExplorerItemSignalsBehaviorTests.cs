using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.TestSupport.Common;
using DataOrganizer.UI.Behaviors;
using DataOrganizer.UI.Dto;
using DataOrganizer.UI.UnitTests.TestHelpers;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Subjects;
using System.Threading.Tasks;
using System.Windows.Input;

namespace DataOrganizer.UI.UnitTests.Behaviors;

/// <summary>
/// Tests of <see cref="ExplorerItemSignalsBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class ExplorerItemSignalsBehaviorTests
{
	#region Data
	/// <summary>
	/// Item of the list that the tests ask to show.
	/// </summary>
	private const string Item = "Second";

	/// <summary>
	/// Items of the list.
	/// </summary>
	private static readonly string[] Items = ["First", Item, "Third"];
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="ExplorerItemSignalsBehavior.ScrollSignal" />: an object far down the list is brought into view and left
	/// unselected.
	/// </summary>
	[AvaloniaTest]
	public void ScrollSignal_Brings_The_Object_Into_View_Without_Selecting_It()
	{
		// Arrange
		string[] items = [.. Enumerable.Range(0, 100).Select(static x => $"Item {x}")];

		ICommand selectCommand = Substitute.For<ICommand>();

		Subject<IReadOnlyList<object>> scrollSignal = new();

		ListBox list = new()
		{
			ItemsSource = items
		};

		ExplorerItemSignalsBehavior sut = new()
		{
			ScrollSignal = scrollSignal,
			SelectCommand = selectCommand
		};

		Interaction
			.GetBehaviors(list)
			.Add(sut);

		Window window = new()
		{
			Content = list,
			Height = 200.0,
			Width = 300.0
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		Control? rowBefore = list.ContainerFromItem(items[^1]);

		// Act
		scrollSignal.OnNext([items[^1]]);

		Control? rowAfter = list.ContainerFromItem(items[^1]);

		// Assert
		rowBefore
			.Should()
			.BeNull();

		rowAfter
			.Should()
			.NotBeNull();

		selectCommand
			.DidNotReceiveWithAnyArgs()
			.Execute(default);
	}

	/// <summary>
	/// <see cref="ExplorerItemSignalsBehavior.ShowSignal" />: a show that fails reaches
	/// <see cref="ExplorerItemSignalsBehavior.ExceptionHandler" />.
	/// </summary>
	[AvaloniaTest]
	public void ShowSignal_Hands_A_Failed_Show_To_The_Exception_Handler()
	{
		// Arrange
		ITaskExceptionHandler exceptionHandler = Substitute.For<ITaskExceptionHandler>();

		ICommand selectCommand = Substitute.For<ICommand>();

		Subject<ShownObject> showSignal = new();

		selectCommand
			.When(x => x.Execute(Item))
			.Throw(new InvalidOperationException());

		ListBox list = new()
		{
			ItemsSource = Items
		};

		ExplorerItemSignalsBehavior sut = new()
		{
			ExceptionHandler = exceptionHandler,
			SelectCommand = selectCommand,
			ShowSignal = showSignal,
			TimeProvider = new FakeTimeProvider()
		};

		Interaction
			.GetBehaviors(list)
			.Add(sut);

		Window window = new()
		{
			Content = list,
			Height = 200.0,
			Width = 300.0
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		showSignal.OnNext(new([Item], NotePlace: null));

		// Assert
		exceptionHandler
			.Received(1)
			.Watch(Arg.Is<Task>(x => x.IsFaulted));
	}

	/// <summary>
	/// <see cref="ExplorerItemSignalsBehavior.ShowSignal" />: an object asked for in a window that loads only after the
	/// limit of the wait is left unselected.
	/// </summary>
	[AvaloniaTest]
	public async Task ShowSignal_Leaves_The_Object_When_Its_Window_Loads_Too_Late()
	{
		// Arrange
		FakeTimeProvider time = new();

		ICommand selectCommand = Substitute.For<ICommand>();

		Subject<ShownObject> showSignal = new();

		ListBox list = new()
		{
			ItemsSource = Items
		};

		ExplorerItemSignalsBehavior sut = new()
		{
			SelectCommand = selectCommand,
			ShowSignal = showSignal,
			TimeProvider = time
		};

		Interaction
			.GetBehaviors(list)
			.Add(sut);

		Window window = new()
		{
			Content = list,
			Height = 200.0,
			Width = 300.0
		};

		showSignal.OnNext(new([Item], NotePlace: null));

		// Act
		time.Advance(TimeSpan.FromSeconds(2));

		window.Show();

		// A selection, were it made, would come within this wait.
		await Dispatcher
			.UIThread
			.RunJobsForAsync(repeats: 30);

		// Assert
		selectCommand
			.DidNotReceiveWithAnyArgs()
			.Execute(default);
	}

	/// <summary>
	/// <see cref="ExplorerItemSignalsBehavior.ShowSignal" />: an object asked for after the list has left the tree and come
	/// back is selected.
	/// </summary>
	[AvaloniaTest]
	public void ShowSignal_Selects_The_Object_After_The_List_Comes_Back()
	{
		// Arrange
		ICommand selectCommand = Substitute.For<ICommand>();

		Subject<ShownObject> showSignal = new();

		ListBox list = new()
		{
			ItemsSource = Items
		};

		ExplorerItemSignalsBehavior sut = new()
		{
			SelectCommand = selectCommand,
			ShowSignal = showSignal,
			TimeProvider = new FakeTimeProvider()
		};

		Interaction
			.GetBehaviors(list)
			.Add(sut);

		Window window = HeadlessWindow.Show(list);

		window.Content = null;

		Dispatcher
			.UIThread
			.RunJobs();

		window.Content = list;

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		showSignal.OnNext(new([Item], NotePlace: null));

		// Assert
		selectCommand
			.Received(1)
			.Execute(Item);
	}

	/// <summary>
	/// <see cref="ExplorerItemSignalsBehavior.ShowSignal" />: an object asked for before its window has loaded is selected
	/// as the window loads, with no pause after it.
	/// </summary>
	[AvaloniaTest]
	public void ShowSignal_Selects_The_Object_As_Its_Window_Loads()
	{
		// Arrange
		ICommand selectCommand = Substitute.For<ICommand>();

		Subject<ShownObject> showSignal = new();

		ListBox list = new()
		{
			ItemsSource = Items
		};

		ExplorerItemSignalsBehavior sut = new()
		{
			SelectCommand = selectCommand,
			ShowSignal = showSignal,
			TimeProvider = new FakeTimeProvider()
		};

		Interaction
			.GetBehaviors(list)
			.Add(sut);

		Window window = new()
		{
			Content = list,
			Height = 200.0,
			Width = 300.0
		};

		showSignal.OnNext(new([Item], NotePlace: null));

		// Act
		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		selectCommand
			.Received(1)
			.Execute(Item);
	}

	/// <summary>
	/// <see cref="ExplorerItemSignalsBehavior.ShowSignal" />: an object asked for in a loaded window is selected at once.
	/// </summary>
	[AvaloniaTest]
	public void ShowSignal_Selects_The_Object_At_Once_In_A_Loaded_Window()
	{
		// Arrange
		ICommand selectCommand = Substitute.For<ICommand>();

		Subject<ShownObject> showSignal = new();

		ListBox list = new()
		{
			ItemsSource = Items
		};

		ExplorerItemSignalsBehavior sut = new()
		{
			SelectCommand = selectCommand,
			ShowSignal = showSignal,
			TimeProvider = new FakeTimeProvider()
		};

		Interaction
			.GetBehaviors(list)
			.Add(sut);

		Window window = new()
		{
			Content = list,
			Height = 200.0,
			Width = 300.0
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		showSignal.OnNext(new([Item], NotePlace: null));

		// Assert
		selectCommand
			.Received(1)
			.Execute(Item);
	}

	/// <summary>
	/// <see cref="ExplorerItemSignalsBehavior.ShowSignal" />: the list leaves the tree a second time without a failure and
	/// cancels the show started since it came back.
	/// </summary>
	[AvaloniaTest]
	public async Task ShowSignal_Stops_The_Show_When_The_List_Leaves_The_Tree_Again()
	{
		// Arrange
		ITaskExceptionHandler exceptionHandler = Substitute.For<ITaskExceptionHandler>();

		List<Task> shows = [];

		Subject<ShownObject> showSignal = new();

		exceptionHandler.Watch(Arg.Do<Task>(shows.Add));

		ListBox list = new()
		{
			ItemsSource = Items
		};

		ExplorerItemSignalsBehavior sut = new()
		{
			ExceptionHandler = exceptionHandler,
			ShowSignal = showSignal,
			TimeProvider = new FakeTimeProvider()
		};

		Interaction
			.GetBehaviors(list)
			.Add(sut);

		Window window = HeadlessWindow.Show(list);

		window.Content = null;

		Dispatcher
			.UIThread
			.RunJobs();

		window.Content = list;

		Dispatcher
			.UIThread
			.RunJobs();

		showSignal.OnNext(new([Item], NotePlace: null));

		// Act
		window.Content = null;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		Func<Task> wait = () => shows.Single().WithHangLimitAsync();

		await wait
			.Should()
			.ThrowAsync<OperationCanceledException>();
	}
	#endregion
}
