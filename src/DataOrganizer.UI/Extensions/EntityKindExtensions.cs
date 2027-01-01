using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Shared.Properties;
using System.Diagnostics;

namespace DataOrganizer.UI.Extensions;

/// <summary>
/// Names the kinds of the objects of the tree.
/// </summary>
internal static class EntityKindExtensions
{
	#region Methods
	/// <summary>
	/// Returns the name of the kind in the language of the interface.
	/// </summary>
	public static string GetDisplayName(this EntityKind kind) => kind switch
	{
		EntityKind.Folder => Strings.Folder,
		EntityKind.File => Strings.File,
		EntityKind.Dataset => Strings.Dataset,
		_ => throw new UnreachableException()
	};
	#endregion
}
