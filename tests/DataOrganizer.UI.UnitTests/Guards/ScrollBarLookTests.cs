using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.NUnit;
using Avalonia.Styling;
using Avalonia.VisualTree;
using AwesomeAssertions;
using DataOrganizer.UI.Controls.Text;
using DataOrganizer.UI.UnitTests.TestHelpers;
using DataOrganizer.UI.UnitTests.TestHelpers.Factories;
using System;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Guards;

/// <summary>
/// Guards that every scroll bar of the app is the narrow rounded one of Material and keeps its width while the pointer
/// is away from it, in the Material theme of the app and in the Fluent theme of the text editors alike.
/// </summary>
[TestFixture]
internal sealed class ScrollBarLookTests
{
	#region Data
	/// <summary>
	/// Key of the theme of the narrow rounded scroll bar of Material.
	/// </summary>
	private const string RoundedScrollBarThemeKey = "MaterialModernScrollBar";

	/// <summary>
	/// Text of a document that runs past the view both down and across.
	/// </summary>
	private static readonly string WideTail = new('x', 300);
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="ConsoleLogViewer" />: both scroll bars of the log stay expanded without the pointer.
	/// </summary>
	[AvaloniaTest]
	public void ConsoleLogViewer_Keeps_Its_Scroll_Bars_Expanded()
	{
		// Arrange
		ConsoleLogViewer sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 100, tail: WideTail)
		};

		// Act
		HeadlessWindow.ShowInFluentTheme(sut);

		// Assert
		GetScrollBars(sut.GetScrollViewer()).Select(static x => x.IsExpanded)
			.Should()
			.Equal(true, true);
	}

	/// <summary>
	/// <see cref="ConsoleLogViewer" />: both scroll bars of the log are the rounded ones of the app, not those of the
	/// Fluent theme it brings.
	/// </summary>
	[AvaloniaTest]
	public void ConsoleLogViewer_Shows_The_Rounded_Scroll_Bars()
	{
		// Arrange
		ConsoleLogViewer sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 100, tail: WideTail)
		};

		ControlTheme theme = FindRoundedScrollBarTheme();

		// Act
		HeadlessWindow.ShowInFluentTheme(sut);

		// Assert
		GetScrollBars(sut.GetScrollViewer()).Select(static x => x.Theme)
			.Should()
			.Equal(theme, theme);
	}

	/// <summary>
	/// <see cref="DocumentTextEditor" />: both scroll bars of the text stay expanded without the pointer.
	/// </summary>
	[AvaloniaTest]
	public void DocumentTextEditor_Keeps_Its_Scroll_Bars_Expanded()
	{
		// Arrange
		using DocumentTextEditor sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 100, tail: WideTail)
		};

		// Act
		HeadlessWindow.ShowInFluentTheme(sut);

		// Assert
		GetScrollBars(sut.GetScrollViewer()).Select(static x => x.IsExpanded)
			.Should()
			.Equal(true, true);
	}

	/// <summary>
	/// <see cref="DocumentTextEditor" />: both scroll bars of the text are the rounded ones of the app, not those of the
	/// Fluent theme it brings.
	/// </summary>
	[AvaloniaTest]
	public void DocumentTextEditor_Shows_The_Rounded_Scroll_Bars()
	{
		// Arrange
		using DocumentTextEditor sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 100, tail: WideTail)
		};

		ControlTheme theme = FindRoundedScrollBarTheme();

		// Act
		HeadlessWindow.ShowInFluentTheme(sut);

		// Assert
		GetScrollBars(sut.GetScrollViewer()).Select(static x => x.Theme)
			.Should()
			.Equal(theme, theme);
	}

	/// <summary>
	/// <see cref="ScrollViewer" />: both scroll bars stay expanded without the pointer, in the theme of the app and in the
	/// Fluent theme.
	/// </summary>
	[AvaloniaTest]
	public void ScrollViewer_Keeps_Its_Scroll_Bars_Expanded([Values] bool isFluent)
	{
		// Arrange
		ScrollViewer sut = new()
		{
			Content = new Border
			{
				Height = 2000.0,
				Width = 2000.0
			},
			HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto
		};

		// Act
		if (isFluent)
		{
			HeadlessWindow.ShowInFluentTheme(sut);
		}
		else
		{
			HeadlessWindow.Show(sut);
		}

		// Assert
		GetScrollBars(sut).Select(static x => x.IsExpanded)
			.Should()
			.Equal(true, true);
	}

	/// <summary>
	/// <see cref="ScrollViewer" />: both scroll bars are the rounded ones of the app, in the theme of the app and in the
	/// Fluent theme.
	/// </summary>
	[AvaloniaTest]
	public void ScrollViewer_Shows_The_Rounded_Scroll_Bars([Values] bool isFluent)
	{
		// Arrange
		ScrollViewer sut = new()
		{
			Content = new Border
			{
				Height = 2000.0,
				Width = 2000.0
			},
			HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto
		};

		ControlTheme theme = FindRoundedScrollBarTheme();

		// Act
		if (isFluent)
		{
			HeadlessWindow.ShowInFluentTheme(sut);
		}
		else
		{
			HeadlessWindow.Show(sut);
		}

		// Assert
		GetScrollBars(sut).Select(static x => x.Theme)
			.Should()
			.Equal(theme, theme);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the theme of the narrow rounded scroll bar of Material from the resources of the app.
	/// </summary>
	private static ControlTheme FindRoundedScrollBarTheme()
	{
		return Application.Current?.FindResource(RoundedScrollBarThemeKey) as ControlTheme
			?? throw new InvalidOperationException($"The app has no {RoundedScrollBarThemeKey} theme.");
	}

	/// <summary>
	/// Returns the scroll bars of the template of a scroll viewer.
	/// </summary>
	private static ScrollBar[] GetScrollBars(ScrollViewer scrollViewer)
	{
		return [.. scrollViewer
			.GetVisualDescendants()
			.OfType<ScrollBar>()];
	}
	#endregion
}
