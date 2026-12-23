using DataOrganizer.Database.Entities.Models;
using DataOrganizer.Hierarchy.Dto;
using Mapster;

namespace DataOrganizer.Hierarchy.Services;

/// <summary>
/// Rules that map the stored entities to the objects of the explorer tree.
/// </summary>
internal sealed class EntityMappingRegister : IRegister
{
	#region Methods
	/// <inheritdoc />
	public void Register(TypeAdapterConfig config)
	{
		// Stryker disable once Statement : Mapster maps the hotkeys by name without the rule as well
		config.NewConfig<HotkeyEntity, HotkeyDto>();

		config
			.NewConfig<FileEntity, FileDto>()
			.Ignore(dest => dest.Parent!);

		config
			.NewConfig<FolderEntity, FolderDto>()
			.Ignore(dest => dest.Parent!)
			.Ignore(dest => dest.Children);

		config
			.NewConfig<ExplorerItemBase, ExplorerItemDtoBase>()
			.MapWith(src => src.GetType() == typeof(FileEntity)
				? ((FileEntity)src).Adapt<FileDto>(config)
				: ((FolderEntity)src).Adapt<FolderDto>(config));
	}
	#endregion
}
