using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Dto;
using Microsoft.CodeAnalysis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Reads the projects of the source folder and the public types they declare.
/// </summary>
internal static class SourceProjectReader
{
	#region Data
	/// <summary>
	/// Property of a project file that tells the kind of its output.
	/// </summary>
	private const string OutputTypeName = "OutputType";

	/// <summary>
	/// Kinds of output of a program.
	/// </summary>
	private static readonly string[] ProgramOutputTypes = ["Exe", "WinExe"];
	#endregion

	#region Methods
	/// <summary>
	/// Finds the public types that the files of the projects declare outside other types, each with its project.
	/// </summary>
	public static Dictionary<INamedTypeSymbol, SourceProject> FindPublicTypes(Compilation compilation, IEnumerable<SourceProject> projects)
	{
		return new(
			projects.SelectMany(project => DeclaredTypeReader
				.FindTypes(compilation, project.Folder)
				.Where(static x => x is { ContainingType: null, DeclaredAccessibility: Accessibility.Public })
				.Select(type => KeyValuePair.Create(type, project))),
			SymbolEqualityComparer.Default);
	}

	/// <summary>
	/// Reads a project from its file.
	/// </summary>
	public static SourceProject Read(TextFile project)
	{
		return new()
		{
			Folder = project.FilePath[..(project.FilePath.LastIndexOf('/', StringComparison.Ordinal) + 1)],
			IsProgram = XDocument
				.Parse(project.Text)
				.Descendants(OutputTypeName)
				.Any(static x => ProgramOutputTypes.Contains(x.Value)),
			Name = SolutionProjects.GetName(project.FilePath)
		};
	}

	/// <summary>
	/// Reads the projects of the source folder.
	/// </summary>
	public static SourceProject[] ReadProjects()
	{
		return
		[
			.. RepositoryFiles
				.EnumerateRepositoryFiles("*.csproj")
				.Where(static x => x.FilePath.StartsWith(RepositoryFiles.SourcePrefix, StringComparison.Ordinal))
				.Select(Read)
		];
	}
	#endregion
}
