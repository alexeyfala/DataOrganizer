using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using DataOrganizer.UI.Behaviors.Input;
using DataOrganizer.UI.Controls;
using DataOrganizer.UI.Controls.Text;
using DataOrganizer.UI.UnitTests.TestHelpers;
using DataOrganizer.UI.Views;
using Microsoft.Extensions.Time.Testing;
using System.Collections.ObjectModel;
using System.Reactive;
using System.Reactive.Subjects;

namespace DataOrganizer.UI.UnitTests.Behaviors.Input;

/// <summary>
/// Tests of <see cref="FocusDocumentOnSignalBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class FocusDocumentOnSignalBehaviorTests
{
	#region Methods
	/// <summary>
	/// <see cref="FocusDocumentOnSignalBehavior.Signal" />: the focus comes from elsewhere in the window to the active half of the
	/// text.
	/// </summary>
	[AvaloniaTest]
	public void Signal_Gives_The_Focus_To_The_Active_Half()
	{
		// Arrange
		FakeTimeProvider time = new();

		using Subject<Unit> signal = new();

		using DocumentEditorView view = new()
		{
			IsSplit = true,
			RunOnce = time.RunOnce
		};

		Interaction
			.GetBehaviors(view)
			.Add(new FocusDocumentOnSignalBehavior
			{
				Signal = signal
			});

		TextBox outside = new();

		HeadlessWindow.Show(new DockPanel
		{
			Children =
			{
				outside,
				view
			}
		});

		DocumentTextEditor lowerEditor = view
			.Editor
			.FindSecondaryEditor()!;

		lowerEditor
			.TextArea
			.Focus();

		outside.Focus();

		// Act
		signal.OnNext(Unit.Default);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		lowerEditor.TextArea.IsFocused
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="FocusDocumentOnSignalBehavior.Signal" />: a text in place of a closed tab, which gets no focus by itself, takes
	/// it.
	/// </summary>
	[AvaloniaTest]
	public void Signal_Gives_The_Focus_To_The_Tab_In_Place_Of_A_Closed_One()
	{
		// Arrange
		const string closed = "closed";

		FakeTimeProvider time = new();

		using Subject<Unit> signal = new();

		using DocumentEditorView view = new()
		{
			RunOnce = time.RunOnce
		};

		Interaction
			.GetBehaviors(view)
			.Add(new FocusDocumentOnSignalBehavior
			{
				Signal = signal
			});

		ObservableCollection<string> items = [closed, "shown"];

		HeadlessWindow.Show(new DocumentTabControl
		{
			ContentTemplate = new FuncDataTemplate<string>((x, _) => x == closed ? new Border() : view),
			HandsFocusOn = false,
			ItemsSource = items
		});

		items.Remove(closed);

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		signal.OnNext(Unit.Default);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		view.Editor.ActiveEditor.TextArea.IsFocused
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="FocusDocumentOnSignalBehavior.Signal" />: a text in a tab the user has left takes the focus only once its tab
	/// is shown again.
	/// </summary>
	[AvaloniaTest]
	public void Signal_Out_Of_Sight_Waits_For_The_Tab()
	{
		// Arrange
		FakeTimeProvider time = new();

		using Subject<Unit> signal = new();

		using DocumentEditorView view = new()
		{
			RunOnce = time.RunOnce
		};

		Interaction
			.GetBehaviors(view)
			.Add(new FocusDocumentOnSignalBehavior
			{
				Signal = signal
			});

		TextBox outside = new();

		TabControl tabs = new()
		{
			Items =
			{
				new TabItem
				{
					Content = view
				},
				new TabItem()
			}
		};

		HeadlessWindow.Show(new DockPanel
		{
			Children =
			{
				outside,
				tabs
			}
		});

		tabs.SelectedIndex = 1;

		Dispatcher
			.UIThread
			.RunJobs();

		outside.Focus();

		// Act
		signal.OnNext(Unit.Default);

		Dispatcher
			.UIThread
			.RunJobs();

		bool isFocusLeftOutside = outside.IsFocused;

		tabs.SelectedIndex = 0;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		isFocusLeftOutside
			.Should()
			.BeTrue();

		view.Editor.ActiveEditor.TextArea.IsFocused
			.Should()
			.BeTrue();
	}
	#endregion
}
