using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AwesomeAssertions;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.Security.Helpers;
using DataOrganizer.TestSupport.Common;
using DataOrganizer.UI.UnitTests.TestHelpers;
using DataOrganizer.UI.UnitTests.TestHelpers.Factories;
using DataOrganizer.UI.Views;
using Material.Icons.Avalonia;
using Material.Styles.Controls;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Templates;

/// <summary>
/// Tests of <c>DatasetTemplates.axaml</c> resources.
/// </summary>
[TestFixture]
internal sealed class DatasetTemplatesTests
{
	#region Data
	/// <summary>
	/// Key of the template of a group of records.
	/// </summary>
	private const string RecordsGroupTemplateKey = "RecordsGroupTemplate";

	/// <summary>
	/// Key of the template of a value record.
	/// </summary>
	private const string ValueRecordTemplateKey = "ValueRecordTemplate";
	#endregion

	#region Methods
	/// <summary>
	/// <c>RecordsGroupTemplate</c>: a group view that takes another group, as a reused container gives it, shows the records
	/// of the new group in the record views it built for the group before.
	/// </summary>
	[AvaloniaTest]
	public void RecordsGroupTemplate_Shows_Another_Group_In_The_Record_Views_It_Built()
	{
		// Arrange
		RecordsGroup first = new()
		{
			Children = [.. DatasetRecordFactory.CreateValueRecords(2)]
		};

		RecordsGroup second = new()
		{
			Children = [.. DatasetRecordFactory.CreateValueRecords(2)]
		};

		IDataTemplate template = (IDataTemplate)Application.Current!.FindResource(RecordsGroupTemplateKey)!;

		Decorator host = new()
		{
			Child = template.Build(first),
			DataContext = first
		};

		Window window = HeadlessWindow.Show(host);

		DatasetFieldView[] built = [.. host.GetVisualDescendants().OfType<DatasetFieldView>()];

		// Act
		host.DataContext = second;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		DatasetFieldView[] shown = [.. host.GetVisualDescendants().OfType<DatasetFieldView>().Where(static x => x.IsEffectivelyVisible)];

		window.Close();

		shown
			.Should()
			.HaveCount(built.Length);

		shown.Where(x => !built.Contains(x))
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// <c>RecordsGroupTemplate</c>: a group view that takes a group of the other state, as a reused container gives it,
	/// shows that state at once, its content and its chevron, instead of animating to it.
	/// </summary>
	[AvaloniaTest]
	public void RecordsGroupTemplate_Shows_The_State_Of_Another_Group_At_Once()
	{
		// Arrange
		RecordsGroup collapsed = new()
		{
			IsExpanded = false
		};

		IDataTemplate template = (IDataTemplate)Application.Current!.FindResource(RecordsGroupTemplateKey)!;

		Decorator host = new()
		{
			Child = template.Build(collapsed),
			DataContext = collapsed
		};

		Window window = HeadlessWindow.Show(host);

		// Act
		host.DataContext = new RecordsGroup();

		Dispatcher
			.UIThread
			.RunJobs();

		AvaloniaHeadlessPlatform.ForceRenderTimerTick();

		// Assert
		double multiplier = host
			.GetVisualDescendants()
			.OfType<ContentExpandControl>()
			.Single()
			.Multiplier;

		// The sine of the angle of the chevron: 1 once it points down.
		double chevronSine = host
			.GetVisualDescendants()
			.OfType<MaterialIcon>()
			.Single(static x => x.Classes.Contains("HeaderChevron"))
			.RenderTransform!
			.Value
			.M12;

		window.Close();

		multiplier
			.Should()
			.Be(1.0);

		chevronSine
			.Should()
			.BeApproximately(1.0, 1e-9);
	}

	/// <summary>
	/// <c>ValueRecordTemplate</c>: the note of a value record is headed by the text the record shows, its value or the mask
	/// of a hidden one, and follows a change of <see cref="ValueRecordBase.IsHidden" />.
	/// </summary>
	[AvaloniaTest]
	public void ValueRecordTemplate_Heads_The_Note_With_The_Shown_Text([Values] bool isHidden)
	{
		// Arrange
		string value = RandomString.Create(10);

		string expected = isHidden
			? SecretMask.Apply(value, isHidden: true)!
			: value;

		ValueRecord record = new()
		{
			IsHidden = !isHidden,
			Note = RandomString.Create(10),
			Value = value
		};

		ContentControl host = new()
		{
			Content = record,
			ContentTemplate = (IDataTemplate)Application.Current!.FindResource(ValueRecordTemplateKey)!
		};

		Window window = new()
		{
			Content = host
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		record.IsHidden = isHidden;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		NoteView note = host
			.GetVisualDescendants()
			.OfType<NoteView>()
			.Single();

		string? noteName = note.NoteName;

		window.Close();

		noteName
			.Should()
			.Be(expected);
	}
	#endregion
}
