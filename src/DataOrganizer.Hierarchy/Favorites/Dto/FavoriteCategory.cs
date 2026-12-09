using CommunityToolkit.Mvvm.ComponentModel;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Enums;
using DataOrganizer.Hierarchy.Interfaces;
using System.Collections.ObjectModel;
using System.Diagnostics;

namespace DataOrganizer.Hierarchy.Favorites.Dto;

/// <summary>
/// The favorite files of one folder, shown as a category of the favorites window.
/// </summary>
[DebuggerDisplay($"{nameof(Id)} = {{{nameof(Id)}}}, {nameof(Name)} = {{{nameof(Name)}}}")]
[ObservableObject]
public sealed partial class FavoriteCategory : EntityDtoBase, INamed
{
	#region Properties
	/// <summary>
	/// Child objects.
	/// </summary>
	public required Collection<FileDto> Children { get; init; }

	/// <summary>
	/// Encryption status of the folder the category stands for.
	/// </summary>
	public required EncryptionStatus EncryptionStatus { get; init; }

	/// <summary>
	/// Name.
	/// </summary>
	public required string Name { get; init; }
	#endregion
}
