using AwesomeAssertions;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using DataOrganizer.TestSupport.Guards.Dto;
using DataOrganizer.UI.UnitTests.TestHelpers.Attributes;
using DataOrganizer.UI.Views;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;

namespace DataOrganizer.UI.UnitTests.Guards;

/// <summary>
/// Guards that every view that shows a note has its tests of the input inside an open note, as the popup of a note passes
/// its input on to the elements around it.
/// </summary>
[Guard]
[TestFixture]
internal sealed class NoteHostTests
{
	#region Data
	/// <summary>
	/// Elements that show a note: the note itself and the views that hold one.
	/// </summary>
	private static readonly string[] NoteCarriers = [nameof(DatasetFieldView), nameof(IconsBlock), nameof(NoteView)];
	#endregion

	#region Methods
	/// <summary>
	/// The views that show a note, in their markup or through the templates they take, are the ones the tests marked with
	/// <see cref="NoteHostAttribute" /> name.
	/// </summary>
	[Test]
	public void Views_That_Show_A_Note_Have_Tests_Of_The_Input_Inside_It()
	{
		// Arrange
		MarkupFile[] markup = [.. RepositoryFiles.EnumerateProjectMarkup()];

		string?[] tested =
		[
			.. typeof(NoteHostTests)
				.Assembly
				.GetTypes()
				.SelectMany(static x => x.GetMethods())
				.SelectMany(static x => x.GetCustomAttributes<NoteHostAttribute>())
				.Select(static x => x.View.FullName)
				.Distinct()
		];

		// Act
		string[] views = [.. FindViewsShowingNotes(markup)];

		// Assert
		tested
			.Should()
			.NotBeEmpty();

		views
			.Should()
			.BeEquivalentTo(tested);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Finds the types of the views whose markup holds a note or takes a resource that shows one, directly or through
	/// other resources; the note and the views that hold one are left out.
	/// </summary>
	private static IEnumerable<string> FindViewsShowingNotes(MarkupFile[] markup)
	{
		XDocument[] documents = [.. markup.Select(static x => x.Document)];

		ILookup<string, XElement> resources = documents
			.SelectMany(static x => x.Descendants())
			.Where(static x => x.Attribute(XamlNames.Key) is not null)
			.ToLookup(static x => x.Attribute(XamlNames.Key)!.Value);

		HashSet<string> noteKeys =
		[
			.. resources
				.Where(static x => x.Any(ShowsNoteItself))
				.Select(static x => x.Key)
		];

		// A resource that takes a resource showing a note shows the note too.
		while (resources.FirstOrDefault(x => !noteKeys.Contains(x.Key) && x.Any(element => TakesAnyOf(element, noteKeys))) is { } next)
		{
			noteKeys.Add(next.Key);
		}

		return documents
			.Where(x => x.Root!.Attribute(XamlNames.Class) is { } type
				&& !NoteCarriers.Contains(type.Value.Split('.')[^1])
				&& (ShowsNoteItself(x.Root!) || TakesAnyOf(x.Root!, noteKeys)))
			.Select(static x => x.Root!.Attribute(XamlNames.Class)!.Value);
	}

	/// <summary>
	/// Tells whether an element is a note or a view that holds one, or holds one inside it.
	/// </summary>
	private static bool ShowsNoteItself(XElement element)
	{
		return element
			.DescendantsAndSelf()
			.Any(static x => NoteCarriers.Contains(x.Name.LocalName));
	}

	/// <summary>
	/// Tells whether an element or one inside it takes one of the resources.
	/// </summary>
	private static bool TakesAnyOf(XElement element, HashSet<string> keys)
	{
		return MarkupResourceKeys
			.ReadReferenced(element)
			.Any(keys.Contains);
	}
	#endregion
}
