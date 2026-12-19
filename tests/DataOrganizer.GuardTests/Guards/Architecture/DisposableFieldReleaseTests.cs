using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.TestStyle;
using DataOrganizer.TestSupport.Guards;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Disposables;
using System.Reflection;
using System.Threading.Tasks;

namespace DataOrganizer.GuardTests.Guards.Architecture;

/// <summary>
/// Guards the fields of the application against resources that their type creates and never releases.
/// </summary>
[Guard]
[TestFixture]
internal sealed class DisposableFieldReleaseTests
{
	#region Data
	/// <summary>
	/// Instance fields that a type declares itself, public or not.
	/// </summary>
	private const BindingFlags DeclaredInstanceFields = BindingFlags.DeclaredOnly
		| BindingFlags.Instance
		| BindingFlags.Public
		| BindingFlags.NonPublic;

	/// <summary>
	/// Start of the path of a syntax tree of the application.
	/// </summary>
	private const string SourcePrefix = $"{RepositoryFiles.SourceFolder}/";
	#endregion

	#region Methods
	/// <summary>
	/// Every field of a disposable type, a task aside, whose value its type creates, that type also releases in a form
	/// <see cref="DisposableReleaseReader.IsReleased" /> knows. CA2213 skips the heirs of a base that disposes them
	/// through a hook, and neither it nor SharpSource follows <c>DisposeWith</c>.
	/// </summary>
	[Test]
	public void Created_Disposable_Fields_Are_Released()
	{
		// Act
		CreatedField[] fields = [.. EnumerateCreatedFields()];

		string[] unreleased =
		[
			.. fields
				.Where(static x => !DisposableReleaseReader.IsReleased(x.Parts, x.Name, x.Type, x.CompositeNames))
				.Select(static x => x.Description)
		];

		// Assert
		fields
			.Should()
			.NotBeEmpty();

		unreleased
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Describes a member by its file, its line, its type and its name.
	/// </summary>
	private static string Describe(SyntaxNode declaration, Type type, string name)
	{
		int line = SourceSyntax.GetLine(declaration, declaration.SpanStart);

		return $"{declaration.SyntaxTree.FilePath}:{line + 1} {type.Name}.{name}";
	}

	/// <summary>
	/// Enumerates the fields of a disposable type, a task aside, that a type of the application declares in its
	/// hand-written code and whose value it creates.
	/// </summary>
	private static IEnumerable<CreatedField> EnumerateCreatedFields()
	{
		ILookup<string, TypeDeclarationSyntax> partsByName = SourceSyntax
			.GetTrees()
			.Where(static x => x.FilePath.StartsWith(SourcePrefix, StringComparison.Ordinal))
			.SelectMany(static x => x.GetRoot().DescendantNodes().OfType<TypeDeclarationSyntax>())
			.ToLookup(GetMetadataName);

		foreach (Type type in AppAssemblies.Enumerate().SelectMany(static x => x.GetTypes()))
		{
			TypeDeclarationSyntax[] parts = [.. partsByName[type.FullName ?? string.Empty]];

			string[] compositeNames = GetCompositeNames(type);

			foreach (FieldInfo field in type.GetFields(DeclaredInstanceFields).Where(static x => IsDisposable(x.FieldType)))
			{
				string name = GetMemberName(field);

				if (DisposableReleaseReader.FindDeclaration(parts, name) is { } declaration
					&& DisposableReleaseReader.IsOwned(parts, name))
				{
					yield return new CreatedField
					{
						CompositeNames = compositeNames,
						Description = Describe(declaration, type, name),
						Name = name,
						Parts = parts,
						Type = field.FieldType
					};
				}
			}
		}
	}

	/// <summary>
	/// Gets the names of the composite disposables of a type and of its bases, which dispose what is added to them.
	/// </summary>
	private static string[] GetCompositeNames(Type type)
	{
		List<string> names = [];

		for (Type? current = type; current is not null; current = current.BaseType)
		{
			names.AddRange(current
				.GetFields(DeclaredInstanceFields)
				.Where(static x => typeof(CompositeDisposable).IsAssignableFrom(x.FieldType))
				.Select(GetMemberName));
		}

		return [.. names];
	}

	/// <summary>
	/// Gets the name of the member a field stands for: the property of a backing field, else the field itself.
	/// </summary>
	private static string GetMemberName(FieldInfo field)
	{
		return field.Name.StartsWith('<', StringComparison.Ordinal)
			? field.Name[1..field.Name.IndexOf('>', StringComparison.Ordinal)]
			: field.Name;
	}

	/// <summary>
	/// Gets the name of a type in the metadata: its namespace, the types around it, and the number of the type
	/// parameters of each.
	/// </summary>
	private static string GetMetadataName(TypeDeclarationSyntax type)
	{
		IEnumerable<string> namespaces = type
			.Ancestors()
			.OfType<BaseNamespaceDeclarationSyntax>()
			.Reverse()
			.Select(static x => x.Name.ToString());

		IEnumerable<string> types = type
			.AncestorsAndSelf()
			.OfType<TypeDeclarationSyntax>()
			.Reverse()
			.Select(static x => x.TypeParameterList is { Parameters.Count: > 0 } list
				? $"{x.Identifier.Text}`{list.Parameters.Count}"
				: x.Identifier.Text);

		return $"{string.Join('.', namespaces)}.{string.Join('+', types)}";
	}

	/// <summary>
	/// Tells whether a field of a type holds a resource: the type is disposable and is no task, which needs no disposal.
	/// </summary>
	private static bool IsDisposable(Type type)
	{
		return (typeof(IDisposable).IsAssignableFrom(type) || typeof(IAsyncDisposable).IsAssignableFrom(type))
			&& !typeof(Task).IsAssignableFrom(type);
	}
	#endregion

	#region Nested Types
	/// <summary>
	/// A field of a disposable type whose value its type creates.
	/// </summary>
	private sealed record CreatedField
	{
		#region Properties
		/// <summary>
		/// Composite disposables of the type of the field and of its bases.
		/// </summary>
		public required string[] CompositeNames { get; init; }

		/// <summary>
		/// File, line, type and name of the field.
		/// </summary>
		public required string Description { get; init; }

		/// <summary>
		/// Name of the member the field stands for.
		/// </summary>
		public required string Name { get; init; }

		/// <summary>
		/// Hand-written parts of the type of the field.
		/// </summary>
		public required TypeDeclarationSyntax[] Parts { get; init; }

		/// <summary>
		/// Type of the field.
		/// </summary>
		public required Type Type { get; init; }
		#endregion
	}
	#endregion
}
