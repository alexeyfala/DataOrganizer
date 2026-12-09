using AwesomeAssertions;
using DataOrganizer.TestSupport.Guards;
using System.Linq;
using System.Text.RegularExpressions;

namespace DataOrganizer.GuardTests.Guards.Versions;

/// <summary>
/// Guards that the analyzer report asks for the PSScriptAnalyzer version its instructions install.
/// </summary>
[Guard]
[TestFixture]
internal sealed partial class PSScriptAnalyzerVersionConsistencyTests
{
	#region Data
	/// <summary>
	/// Instructions that install the module, relative to the repository root.
	/// </summary>
	private const string InstructionsPath = "docs/Development/PSScriptAnalyzer.md";

	/// <summary>
	/// Script of the analyzer report, relative to the repository root.
	/// </summary>
	private const string ReportPath = "build/report-analyzers.ps1";
	#endregion

	#region Methods
	/// <summary>
	/// The report asks for the one version of PSScriptAnalyzer the instructions install.
	/// </summary>
	[Test]
	public void Report_Requires_The_Version_The_Instructions_Install()
	{
		// Arrange
		string[] installed = ReadVersions(InstructionsPath);

		// Act
		string[] required = ReadVersions(ReportPath);

		// Assert
		installed
			.Should()
			.ContainSingle($"{InstructionsPath} must install one version");

		required
			.Should()
			.Equal(installed, $"{ReportPath} must ask for the version {InstructionsPath} installs");
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Reads every version a file names after <c>RequiredVersion</c>, in a command or in a module specification.
	/// </summary>
	private static string[] ReadVersions(string relativePath)
	{
		return [.. RequiredVersionRegex()
			.Matches(RepositoryFiles.ReadText(relativePath))
			.Select(static x => x.Groups["version"].Value)];
	}

	/// <summary>
	/// Matches the version after <c>-RequiredVersion</c> or <c>RequiredVersion = '…'</c>.
	/// </summary>
	[GeneratedRegex(@"RequiredVersion\s*=?\s*'?(?<version>\d+(?:\.\d+)+)")]
	private static partial Regex RequiredVersionRegex();
	#endregion
}
