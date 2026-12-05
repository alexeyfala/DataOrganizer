using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;
using DataOrganizer.TestSupport.Guards;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace DataOrganizer.GuardTests.TestHelpers.Markup;

/// <summary>
/// The file <c>Settings.XamlStyler</c> of the repository, which holds the settings of XAML Styler.
/// </summary>
internal static class XamlStylerSettingsFile
{
	#region Data
	/// <summary>
	/// Name of the file at the repository root.
	/// </summary>
	private const string FileName = "Settings.XamlStyler";
	#endregion

	#region Methods
	/// <summary>
	/// Names each setting whose value is not the one a guard checks the markup by, as <c>file: key = value</c>.
	/// </summary>
	public static string[] FindUnsupported(params (string Key, object Value, object Supported)[] settings)
	{
		return
		[
			.. settings
				.Where(static x => !x.Value.Equals(x.Supported))
				.Select(static x => $"{FileName}: {x.Key} = {JsonSerializer.Serialize(x.Value)} is not supported by the guard")
		];
	}

	/// <summary>
	/// Reads the settings; a key they need and the file lacks fails the read.
	/// </summary>
	/// <exception cref="InvalidDataException">The file holds <c>null</c>.</exception>
	public static XamlStylerSettings Read()
	{
		return JsonSerializer.Deserialize<XamlStylerSettings>(RepositoryFiles.ReadText(FileName))
			?? throw new InvalidDataException($"{FileName} holds no settings.");
	}
	#endregion
}
