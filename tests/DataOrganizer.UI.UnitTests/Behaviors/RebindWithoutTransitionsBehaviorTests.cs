using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AwesomeAssertions;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.UI.Behaviors;
using DataOrganizer.UI.UnitTests.TestHelpers;
using Material.Styles.Controls;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Behaviors;

/// <summary>
/// Tests of <see cref="RebindWithoutTransitionsBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class RebindWithoutTransitionsBehaviorTests
{
	#region Methods
	/// <summary>
	/// <see cref="RebindWithoutTransitionsBehavior" />: once the expander has taken another group, a change of the state of
	/// that group animates again.
	/// </summary>
	[AvaloniaTest]
	public void DataContext_Gives_Back_The_Transitions_For_Later_Changes()
	{
		// Arrange
		RecordsGroup group = new();

		Expander expander = new()
		{
			Content = new Border
			{
				Height = 20.0
			},
			DataContext = new RecordsGroup
			{
				IsExpanded = false
			}
		};

		expander.Bind(Expander.IsExpandedProperty, new ReflectionBinding(nameof(RecordsGroup.IsExpanded)));

		RebindWithoutTransitionsBehavior sut = new();

		sut.Attach(expander);

		_ = HeadlessWindow.Show(expander);

		expander.DataContext = group;

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		group.IsExpanded = false;

		Dispatcher
			.UIThread
			.RunJobs();

		AvaloniaHeadlessPlatform.ForceRenderTimerTick();

		// Assert
		ContentExpandControl expand = expander
			.GetVisualDescendants()
			.OfType<ContentExpandControl>()
			.Single();

		// Animated, the content still shows instead of being gone at once.
		expand.Multiplier
			.Should()
			.BeGreaterThan(0.0);
	}

	/// <summary>
	/// <see cref="RebindWithoutTransitionsBehavior" />: the transitions go off on the attached control alone, so that taking
	/// another group restyles no element inside it.
	/// </summary>
	[AvaloniaTest]
	public void DataContext_Marks_Only_The_Attached_Control()
	{
		// Arrange
		Border content = new()
		{
			Height = 20.0
		};

		Expander expander = new()
		{
			Content = content,
			DataContext = new RecordsGroup()
		};

		RebindWithoutTransitionsBehavior sut = new();

		sut.Attach(expander);

		_ = HeadlessWindow.Show(expander);

		// Act
		expander.DataContext = new RecordsGroup();

		// Assert
		expander.Classes
			.Should()
			.Contain("no-transitions");

		content.Classes
			.Should()
			.NotContain("no-transitions");
	}

	/// <summary>
	/// <see cref="RebindWithoutTransitionsBehavior" />: an expander that takes a group of the other state shows that state
	/// at once instead of animating to it.
	/// </summary>
	[AvaloniaTest]
	public void DataContext_Shows_The_State_Of_Another_Group_At_Once()
	{
		// Arrange
		Expander expander = new()
		{
			Content = new Border
			{
				Height = 20.0
			},
			DataContext = new RecordsGroup
			{
				IsExpanded = false
			}
		};

		expander.Bind(Expander.IsExpandedProperty, new ReflectionBinding(nameof(RecordsGroup.IsExpanded)));

		RebindWithoutTransitionsBehavior sut = new();

		sut.Attach(expander);

		_ = HeadlessWindow.Show(expander);

		// Act
		expander.DataContext = new RecordsGroup();

		Dispatcher
			.UIThread
			.RunJobs();

		AvaloniaHeadlessPlatform.ForceRenderTimerTick();

		// Assert
		ContentExpandControl expand = expander
			.GetVisualDescendants()
			.OfType<ContentExpandControl>()
			.Single();

		expand.Multiplier
			.Should()
			.Be(1.0);
	}
	#endregion
}
