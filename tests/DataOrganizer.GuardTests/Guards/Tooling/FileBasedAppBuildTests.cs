using AwesomeAssertions;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using System;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataOrganizer.GuardTests.Guards.Tooling;

/// <summary>
/// Guards that every program of the build folder builds without warnings: the build of the solution leaves them out.
/// </summary>
[Guard]
[Parallelizable(ParallelScope.Children)]
[TestFixture]
internal sealed class FileBasedAppBuildTests
{
	#region Data
	/// <summary>
	/// Start of the path of the code that the programs include, which builds as a part of them.
	/// </summary>
	private const string SharedPrefix = $"{RepositoryFiles.BuildFolder}/Shared/";
	#endregion

	#region Methods
	/// <summary>
	/// The program builds with no error and no warning.
	/// </summary>
	[TestCaseSource(nameof(ListPrograms))]
	public async Task Program_Builds_Without_Warnings(string program)
	{
		// Arrange
		// A program that runs holds its Debug build, and a repeated build is silent about its warnings without
		// --no-incremental. The audit of NuGet asks nuget.org, so without a network it would fail the build.
		string[] arguments =
		[
			"build",
			program,
			"--configuration",
			"Release",
			"--no-incremental",
			"-p:MSBuildTreatWarningsAsErrors=true",
			"-p:NuGetAudit=false",
			"--verbosity",
			"quiet",
			"--nologo"
		];

		ProcessStartInfo start = new("dotnet", arguments)
		{
			CreateNoWindow = true,
			RedirectStandardOutput = true,
			StandardOutputEncoding = Encoding.UTF8,
			WorkingDirectory = RepositoryFiles.LocateRoot()
		};

		start.Environment["DOTNET_CLI_FORCE_UTF8_ENCODING"] = "true";

		start.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en";

		// Act
		using Process build = Process.Start(start)!;

		string output = await build
			.StandardOutput
			.ReadToEndAsync();

		await build.WaitForExitAsync();

		// Assert
		build.ExitCode
			.Should()
			.Be(0, "the build printed: {0}", output);
	}

	/// <summary>
	/// The build folder has programs, so their check does not pass for want of cases.
	/// </summary>
	[Test]
	public void Programs_Are_Found()
	{
		// Act
		string[] programs = ListPrograms();

		// Assert
		programs
			.Should()
			.NotBeEmpty();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Lists the programs of the build folder, as repository-relative paths written with forward slashes.
	/// </summary>
	private static string[] ListPrograms()
	{
		return [.. RepositoryFiles
			.EnumerateRepositoryCode()
			.Select(static x => x.FilePath)
			.Where(static x => x.StartsWith($"{RepositoryFiles.BuildFolder}/", StringComparison.Ordinal)
				&& !x.StartsWith(SharedPrefix, StringComparison.Ordinal))
			.Order(StringComparer.Ordinal)];
	}
	#endregion
}
