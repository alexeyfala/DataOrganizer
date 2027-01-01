using Avalonia.Data.Converters;
using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Database.Repository.Dto;
using DataOrganizer.Documents.Notes.Helpers;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Shared.Properties;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Extensions;
using DataOrganizer.UI.Extensions;
using DataOrganizer.UI.Helpers.Views;
using Material.Icons;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.UI.Converters;

/// <summary>
/// Stateless one-way value converters of the objects of the tree, referenced via x:Static.
/// </summary>
internal static class ExplorerConverters
{
	#region Properties
	/// <summary>
	/// Icon of the kind of an object.
	/// </summary>
	public static FuncValueConverter<EntityKind, MaterialIconKind> EntityKindToIconKind { get; } =
		new(kind => kind switch
		{
			EntityKind.Folder => IconKinds.Folder,
			EntityKind.File => IconKinds.File,
			EntityKind.Dataset => IconKinds.Dataset,
			_ => default
		});

	/// <inheritdoc cref="EntityKindExtensions.GetDisplayName" />
	public static FuncValueConverter<EntityKind, string> EntityKindToName { get; } = new(static x => x.GetDisplayName());

	/// <summary>
	/// Tooltip of the hotkeys of a file; <c>null</c> for a file without them.
	/// Inputs: [Hotkeys, Hotkeys.Count]; the count only makes the binding read the changed hotkeys again.
	/// </summary>
	public static FuncMultiValueConverter<object?, string?> HotkeysToToolTip { get; } = new(GetHotkeysToolTip);

	/// <inheritdoc cref="NoteHeaderBuilder.Build" />
	public static FuncValueConverter<string?, string?> NoteHeader { get; } = new(NoteHeaderBuilder.Build);
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the tooltip of the hotkeys that come first among the values; <c>null</c> when there are none.
	/// </summary>
	private static string? GetHotkeysToolTip(IEnumerable<object?> values)
	{
		if (values.FirstOrDefault() is not IEnumerable<HotkeyDto> hotkeys)
		{
			return null;
		}

		KeyStroke[] keyStrokes = [.. hotkeys.ToKeyStrokes()];

		if (keyStrokes.Length == 0)
		{
			return null;
		}

		return $"{Strings.Hotkeys}: {keyStrokes.GetHotkeysPresentation()}";
	}
	#endregion
}
