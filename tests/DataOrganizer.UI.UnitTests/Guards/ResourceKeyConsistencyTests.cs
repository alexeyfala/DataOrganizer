using Avalonia;
using Avalonia.Headless.NUnit;
using AwesomeAssertions;
using DataOrganizer.TestSupport.Guards;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace DataOrganizer.UI.UnitTests.Guards;

/// <summary>
/// Guards that every resource key the markup references can still be resolved.
/// </summary>
[Guard]
[TestFixture]
internal sealed class ResourceKeyConsistencyTests
{
	#region Methods
	/// <summary>
	/// Every resource key the markup references is either declared by the application markup
	/// or served by a theme the application merges in.
	/// </summary>
	/// <remarks>
	/// A missing key is invisible to the compiler, so nothing but this test catches a rename
	/// that left a reference behind.
	/// </remarks>
	[AvaloniaTest]
	public void Referenced_Resource_Keys_Are_Declared_Or_Served_By_A_Theme()
	{
		// Arrange
		(string FilePath, XDocument Document)[] markup = [.. RepositoryFiles.EnumerateProjectMarkup()];

		HashSet<string> declared =
		[
			.. markup.SelectMany(static x => MarkupResourceKeys
				.ReadDeclared(x.Document)
				.Select(static key => key.Value))
		];

		(string FilePath, string Key)[] references =
		[
			.. markup.SelectMany(static x => MarkupResourceKeys
				.ReadReferenced(x.Document)
				.Select(key => (x.FilePath, Key: key)))
		];

		// Act
		string[] unresolved = [.. references
			.Where(x => !declared.Contains(x.Key) && !IsServedByTheme(x.Key))
			.Select(x => $"{Path.GetFileName(x.FilePath)}: {x.Key}")
			.Distinct(StringComparer.Ordinal)
			.Order(StringComparer.Ordinal)];

		// Assert
		references
			.Should()
			.NotBeEmpty();

		unresolved
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// <c>True</c> when the running application resolves the key from a merged theme.
	/// </summary>
	private static bool IsServedByTheme(string key)
	{
		Application application = Application.Current!;

		return application.TryGetResource(key, application.ActualThemeVariant, out _);
	}
	#endregion
}
