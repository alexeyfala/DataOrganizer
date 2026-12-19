using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.TestSupport.Guards;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.Guards.CodeStyle;

/// <summary>
/// Guards the shape of the records of the code.
/// </summary>
[Guard]
[TestFixture]
internal sealed class RecordTests
{
	#region Data
	/// <summary>
	/// Most data members a positional record takes; a record with more declares its properties, set by name.
	/// </summary>
	private const int MaxPositionalMembers = 2;
	#endregion

	#region Methods
	/// <summary>
	/// A record with a parameter list takes at most two data members, its parameters and its own settable properties
	/// together; computed and static properties do not count.
	/// </summary>
	[Test]
	public void Positional_Records_Take_At_Most_Two_Data_Members()
	{
		// Act
		RecordDeclarationSyntax[] records = [.. EnumerateRecords()];

		string[] wide =
		[
			.. records
				.Where(static x => x.ParameterList is not null && CountDataMembers(x) > MaxPositionalMembers)
				.Select(Describe)
		];

		// Assert
		records
			.Should()
			.NotBeEmpty();

		wide
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// Every instance property a record declares with a setter takes <c>init</c>, not <c>set</c>; a static property
	/// cannot take <c>init</c> and is left out.
	/// </summary>
	[Test]
	public void Record_Properties_Are_Init_Only()
	{
		// Act
		PropertyDeclarationSyntax[] properties =
		[
			.. EnumerateRecords().SelectMany(static x => x.Members.OfType<PropertyDeclarationSyntax>())
		];

		string[] mutable =
		[
			.. properties
				.Where(static x => HasInstanceAccessor(x, SyntaxKind.SetAccessorDeclaration))
				.Select(Describe)
		];

		// Assert
		properties
			.Should()
			.NotBeEmpty();

		mutable
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Counts the data members of a record: its parameters and its settable properties.
	/// </summary>
	private static int CountDataMembers(RecordDeclarationSyntax record)
	{
		int parameters = record.ParameterList?.Parameters.Count ?? 0;

		int properties = record
			.Members
			.OfType<PropertyDeclarationSyntax>()
			.Count(IsSettable);

		return parameters + properties;
	}

	/// <summary>
	/// Describes a property by its file, its line and its name.
	/// </summary>
	private static string Describe(PropertyDeclarationSyntax property)
	{
		int line = SourceSyntax.GetLine(property, property.Identifier.SpanStart);

		return $"{property.SyntaxTree.FilePath}:{line + 1} {property.Identifier.ValueText}";
	}

	/// <summary>
	/// Describes a record by its file, its line, its name and the number of its data members.
	/// </summary>
	private static string Describe(RecordDeclarationSyntax record)
	{
		int line = SourceSyntax.GetLine(record, record.Identifier.SpanStart);

		return $"{record.SyntaxTree.FilePath}:{line + 1} {record.Identifier.ValueText} ({CountDataMembers(record)})";
	}

	/// <summary>
	/// Enumerates the records of every hand-written source file.
	/// </summary>
	private static IEnumerable<RecordDeclarationSyntax> EnumerateRecords()
	{
		return SourceSyntax
			.GetTrees()
			.SelectMany(static x => x.GetRoot().DescendantNodes().OfType<RecordDeclarationSyntax>());
	}

	/// <summary>
	/// Tells whether an instance property has an accessor of one of the kinds.
	/// </summary>
	private static bool HasInstanceAccessor(PropertyDeclarationSyntax property, params SyntaxKind[] kinds)
	{
		return !property.Modifiers.Any(SyntaxKind.StaticKeyword)
			&& property.AccessorList is { } accessors
			&& accessors.Accessors.Any(x => kinds.Contains(x.Kind()));
	}

	/// <summary>
	/// Tells whether a property holds data a caller sets: an instance property with a <c>set</c> or an <c>init</c>
	/// accessor.
	/// </summary>
	private static bool IsSettable(PropertyDeclarationSyntax property)
	{
		return HasInstanceAccessor(property, SyntaxKind.SetAccessorDeclaration, SyntaxKind.InitAccessorDeclaration);
	}
	#endregion
}
