using System;

namespace DataOrganizer.Documents.ContentSearch.Enums;

/// <summary>
/// What a content search looks into.
/// </summary>
[Flags]
public enum ContentSearchScopes
{
	/// <summary>
	/// Nothing.
	/// </summary>
	None = 0,

	/// <summary>
	/// The groups and the records of datasets.
	/// </summary>
	Datasets = 1 << 0,

	/// <summary>
	/// The texts of files.
	/// </summary>
	Files = 1 << 1,

	/// <summary>
	/// The notes of folders, files and datasets.
	/// </summary>
	Notes = 1 << 2
}
