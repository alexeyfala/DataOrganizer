using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AwesomeAssertions;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.Security.Helpers;
using DataOrganizer.TestSupport.Common;
using DataOrganizer.UI.Views;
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
	/// Key of the template of a value record.
	/// </summary>
	private const string ValueRecordTemplateKey = "ValueRecordTemplate";
	#endregion

	#region Methods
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
