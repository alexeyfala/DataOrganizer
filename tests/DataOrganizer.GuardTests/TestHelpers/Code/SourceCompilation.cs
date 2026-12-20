using DataOrganizer.TestSupport.Guards;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// The hand-written C# of the application and of the tests compiled together, for the guards that need the meaning of
/// the code and not only its syntax.
/// </summary>
internal static class SourceCompilation
{
	#region Data
	/// <summary>
	/// Start of the path of a syntax tree of the build folder, whose programs are compiled each on its own.
	/// </summary>
	private const string BuildPrefix = $"{RepositoryFiles.BuildFolder}/";

	/// <summary>
	/// The compilation, made once.
	/// </summary>
	private static readonly Lazy<CSharpCompilation> Compilation = new(Create);
	#endregion

	#region Methods
	/// <summary>
	/// Gets the compilation of the syntax trees of <see cref="SourceSyntax" />, the build folder left out. Source
	/// generators do not run, so code that uses what they write does not bind.
	/// </summary>
	public static CSharpCompilation Get() => Compilation.Value;
	#endregion

	#region Helpers
	/// <summary>
	/// Compiles the trees against the assemblies of the test process; the assemblies of the projects of the solution are
	/// left out, as the trees declare their types.
	/// </summary>
	private static CSharpCompilation Create()
	{
		HashSet<string> projectNames = [.. EnumerateProjectNames()];

		IEnumerable<MetadataReference> references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
			.Split(Path.PathSeparator)
			.Where(x => !projectNames.Contains(Path.GetFileNameWithoutExtension(x)))
			.Select(static x => MetadataReference.CreateFromFile(x));

		return CSharpCompilation.Create(
			nameof(SourceCompilation),
			SourceSyntax.GetTrees().Where(static x => !x.FilePath.StartsWith(BuildPrefix, StringComparison.Ordinal)),
			references,
			new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
	}

	/// <summary>
	/// Enumerates the names of the projects of the solution, which are the names of their assemblies.
	/// </summary>
	private static IEnumerable<string> EnumerateProjectNames()
	{
		return XDocument
			.Parse(RepositoryFiles.ReadText(RepositoryFiles.SolutionFileName))
			.Descendants("Project")
			.Select(static x => Path.GetFileNameWithoutExtension(x.Attribute("Path")!.Value));
	}
	#endregion
}
