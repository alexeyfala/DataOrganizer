namespace DataOrganizer.Documents.DatasetRecords.Dto;

/// <summary>
/// Scroll position of the record list of a dataset, kept between openings of the file.
/// </summary>
public readonly struct DatasetEditorState
{
	#region Properties
	/// <summary>
	/// Index of the top-most visible record in the dataset list.
	/// Negative value (default <c>-1</c>) means the position has not been saved yet.
	/// </summary>
	public required int TopRecordIndex { get; init; }

	/// <summary>
	/// Distance in pixels from the top edge of the record at <see cref="TopRecordIndex" /> to the top edge of the viewport,
	/// so the scroll position comes back even when the records differ in height.
	/// </summary>
	public required double WithinRecordOffset { get; init; }
	#endregion
}
