using DataOrganizer.Infrastructure.DialogContracts.Helpers;
using DataOrganizer.Shared.Properties;

namespace DataOrganizer.Documents.Notes.Helpers;

/// <summary>
/// Composes the header shown above a note.
/// </summary>
public static class NoteHeaderBuilder
{
	#region Methods
	/// <summary>
	/// Composes a header for a note: the label followed by <paramref name="name" /> in quotes, or the label alone
	/// when the name is blank.
	/// </summary>
	public static string Build(string? name)
	{
		return string.IsNullOrWhiteSpace(name)
			? Strings.Note
			: ObjectHeaderBuilder.Build(Strings.Note, name);
	}
	#endregion
}
