namespace DataOrganizer.GuardTests.TestHelpers;

/// <summary>
/// Tells the project of the solution that a file belongs to.
/// </summary>
internal static class SolutionProjects
{
	#region Methods
	/// <summary>
	/// Gets the name of the project, which is the name of its folder and of its assembly, of a file given by its
	/// repository-relative path under the source or the tests folder, written with forward slashes.
	/// </summary>
	public static string GetName(string filePath) => filePath.Split('/')[1];
	#endregion
}
