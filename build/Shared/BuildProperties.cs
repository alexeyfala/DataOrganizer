using System.Xml.Linq;

namespace DataOrganizer.Build;

/// <summary>
/// Properties of the application that the root Directory.Build.props sets.
/// </summary>
internal static class BuildProperties
{
	#region Methods
	/// <summary>
	/// Reads the first value of the property that is not blank, without the whitespace around it.
	/// </summary>
	/// <exception cref="InvalidDataException">The file sets no such value.</exception>
	public static string Read(string name)
	{
		string path = Path.Combine(RepositoryPaths.Root, "Directory.Build.props");

		return XDocument
			.Load(path)
			.Descendants(name)
			.Select(static x => x.Value.Trim())
			.FirstOrDefault(static x => x.Length > 0)
			?? throw new InvalidDataException($"{path} sets no <{name}>.");
	}
	#endregion
}
