using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.TextProcessing.Dto;

namespace DataOrganizer.Documents.UnitTests.Editor.TestHelpers.Factories;

/// <summary>
/// Factory methods that build places to show in the files of the built-in editor.
/// </summary>
internal static class EditorTargetFactory
{
	#region Methods
	/// <summary>
	/// Creates a <see cref="RecordTarget" /> of a record with a key, or of a group.
	/// </summary>
	public static RecordTarget CreateRecordTarget(
		string? name = "key",
		int position = 0,
		TextQuery? query = null,
		bool isGroup = false,
		int? noteOffset = null)
	{
		return new()
		{
			IsGroup = isGroup,
			Name = name,
			NoteOffset = noteOffset,
			Position = position,
			Query = query
		};
	}

	/// <summary>
	/// Creates a <see cref="TextTarget" />.
	/// </summary>
	public static TextTarget CreateTextTarget(TextQuery query, int offset = 0)
	{
		return new()
		{
			Offset = offset,
			Query = query
		};
	}
	#endregion
}
