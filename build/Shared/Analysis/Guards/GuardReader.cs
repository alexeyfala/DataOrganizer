using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace DataOrganizer.Build;

/// <summary>
/// Finds the guard tests in the sources of the test projects, by their attribute.
/// </summary>
internal static class GuardReader
{
	#region Data
	/// <summary>
	/// Start of the paths of the project of the guards, whose folders are topics.
	/// </summary>
	private const string GuardProjectPrefix = "tests/DataOrganizer.GuardTests/";

	/// <summary>
	/// Attributes that make a method a test.
	/// </summary>
	private static readonly string[] TestAttributes = ["AvaloniaTest", "Test", "TestCase", "TestCaseSource"];
	#endregion

	#region Methods
	/// <summary>
	/// Reads the classes of the guards, sorted by path, those of the project of the guards first.
	/// </summary>
	public static IReadOnlyList<GuardClass> Read()
	{
		return
		[
			.. Directory
				.EnumerateFiles(Path.Combine(RepositoryPaths.Root, "tests"), "*.cs", SearchOption.AllDirectories)
				.Select(static x => Path.GetRelativePath(RepositoryPaths.Root, x).Replace(Path.DirectorySeparatorChar, '/'))
				.SelectMany(ReadFile)
				.OrderByDescending(static x => x.Path.StartsWith(GuardProjectPrefix, StringComparison.Ordinal))
				.ThenBy(static x => x.Path, StringComparer.OrdinalIgnoreCase)
		];
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Tells whether a declaration carries one of the attributes.
	/// </summary>
	private static bool HasAttribute(MemberDeclarationSyntax declaration, params IEnumerable<string> names)
	{
		return declaration
			.AttributeLists
			.SelectMany(static x => x.Attributes)
			.Any(x => names.Contains(x.Name.ToString()));
	}

	/// <summary>
	/// Tells whether a class or a method is marked as a guard.
	/// </summary>
	private static bool IsGuard(MemberDeclarationSyntax declaration) => HasAttribute(declaration, "Guard");

	/// <summary>
	/// Reads the classes of the guards of a file.
	/// </summary>
	private static IEnumerable<GuardClass> ReadFile(string path)
	{
		SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(Path.Combine(RepositoryPaths.Root, path)));

		string[] folders = path.Split('/');

		string topic = path.StartsWith(GuardProjectPrefix, StringComparison.Ordinal) ? folders[^2] : folders[1];

		foreach (ClassDeclarationSyntax type in tree.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>())
		{
			bool isGuard = IsGuard(type);

			MethodDeclarationSyntax[] tests =
			[
				.. type
					.Members
					.OfType<MethodDeclarationSyntax>()
					.Where(x => HasAttribute(x, TestAttributes) && (isGuard || IsGuard(x)))
			];

			if (tests.Length > 0)
			{
				yield return new GuardClass
				{
					Checks = [.. tests.Select(SummaryText.Read)],
					Description = SummaryText.Read(type),
					Name = type.Identifier.Text,
					Path = path,
					Topic = topic
				};
			}
		}
	}
	#endregion
}
