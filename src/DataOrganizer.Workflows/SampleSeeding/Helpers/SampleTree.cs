using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Database.Entities.Models;
using DataOrganizer.Database.Repository.Dto;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.Shared.Common;
using DataOrganizer.Shared.Constants;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Text.Json;

namespace DataOrganizer.Workflows.SampleSeeding.Helpers;

/// <summary>
/// Objects of a run of samples, added one by one under the folder of the run.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Sample data for debugging, kept without tests")]
internal sealed class SampleTree
{
	#region Data
	/// <summary>
	/// Format of the time of a run in the name of its folder.
	/// </summary>
	private const string RunFolderDateFormat = "dd.MM.yyyy HH:mm:ss";

	/// <summary>
	/// Order of the names in a folder: regardless of case, with numbers compared by their value.
	/// </summary>
	private static readonly StringComparer NameComparer = StringComparer.Create(
		CultureInfo.InvariantCulture,
		CompareOptions.IgnoreCase | CompareOptions.NumericOrdering);

	/// <summary>
	/// Objects added so far, each after its folder.
	/// </summary>
	private readonly List<ExplorerItemBase> _items = [];

	/// <summary>
	/// Local time of the run, which names its folder.
	/// </summary>
	private readonly DateTime _localNow;

	/// <summary>
	/// Time of the run in UTC, when every object is created and updated.
	/// </summary>
	private readonly DateTime _now;

	/// <summary>
	/// Position of the folder of the run among the objects of the root.
	/// </summary>
	private readonly int _rootIndex;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="SampleTree" /> class.
	/// </summary>
	public SampleTree(
		DateTime localNow,
		DateTime now,
		int rootIndex)
	{
		_localNow = localNow;

		_now = now;

		_rootIndex = rootIndex;
	}
	#endregion

	#region Methods
	/// <summary>
	/// Returns the text of a dataset that holds records.
	/// </summary>
	public static string SerializeRecords(IEnumerable<DatasetRecordBase> records) => JsonSerializer.Serialize(records, JsonDefaults.Options);

	/// <summary>
	/// Adds a file or a dataset to a folder.
	/// </summary>
	public FileEntity AddFile(
		FolderEntity parent,
		string name,
		EntityKind kind,
		byte[] contents,
		string? note = null,
		bool isFavorite = false,
		KeyStroke[]? hotkey = null)
	{
		Guid id = Guid.NewGuid();

		FileEntity file = new()
		{
			Contents = contents,
			CreatedAt = _now,
			Hotkeys = hotkey is null ? [] : CreateHotkeyEntities(hotkey, id),
			Id = id,
			IsFavorite = isFavorite,
			Kind = kind,
			Name = name,
			Note = EncodeNote(note),
			ParentId = parent.Id,
			UpdatedAt = _now
		};

		_items.Add(file);

		return file;
	}

	/// <summary>
	/// Adds a folder to another one.
	/// </summary>
	public FolderEntity AddFolder(
		FolderEntity parent,
		string name,
		string? note = null)
	{
		return AddFolder(name, note, parent.Id);
	}

	/// <summary>
	/// Adds the folder of the run to the root, named after <paramref name="prefix" /> and the time of the run.
	/// </summary>
	public FolderEntity AddRunFolder(string prefix, string note)
	{
		FolderEntity folder = AddFolder(
			$"{prefix} {_localNow.ToString(RunFolderDateFormat, CultureInfo.InvariantCulture)}",
			note,
			parentId: null);

		folder.Index = _rootIndex;

		return folder;
	}

	/// <summary>
	/// Numbers the children of every folder, subfolders first, then files and datasets, each group by name, and returns the
	/// objects, each after its folder.
	/// </summary>
	public ExplorerItemBase[] Build()
	{
		// The folder of the run keeps the position it was given among the objects of the root.
		IEnumerable<IGrouping<Guid?, ExplorerItemBase>> families = _items
			.Where(x => x.ParentId is not null)
			.GroupBy(x => x.ParentId);

		foreach (IGrouping<Guid?, ExplorerItemBase> children in families)
		{
			foreach ((int index, ExplorerItemBase child) in children
				.OrderBy(x => x.Kind != EntityKind.Folder)
				.ThenBy(x => x.Name, NameComparer)
				.Index())
			{
				child.Index = index;
			}
		}

		return [.. _items];
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the stored keys of the hotkey of a file, in the order they are pressed.
	/// </summary>
	private static Collection<HotkeyEntity> CreateHotkeyEntities(KeyStroke[] hotkey, Guid ownerId) => [.. hotkey.Select((x, index) => new HotkeyEntity
	{
		Code = x.Code,
		Id = Guid.NewGuid(),
		Index = index,
		Mask = x.Mask,
		OwnerId = ownerId
	})];

	/// <summary>
	/// Returns a note of an object that is not encrypted in its stored binary form.
	/// </summary>
	private static byte[]? EncodeNote(string? note) => note is null ? null : TextDefaults.Encoding.GetBytes(note);

	/// <summary>
	/// Adds a folder to the one with an identifier, or to the root when there is none.
	/// </summary>
	private FolderEntity AddFolder(
		string name,
		string? note,
		Guid? parentId)
	{
		FolderEntity folder = new()
		{
			CreatedAt = _now,
			Id = Guid.NewGuid(),
			Kind = EntityKind.Folder,
			Name = name,
			Note = EncodeNote(note),
			ParentId = parentId,
			UpdatedAt = _now
		};

		_items.Add(folder);

		return folder;
	}
	#endregion
}
