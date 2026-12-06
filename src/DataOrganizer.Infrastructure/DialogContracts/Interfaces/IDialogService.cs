using DataOrganizer.Database.Repository.Dto;
using DataOrganizer.Infrastructure.DialogContracts.Dto;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Infrastructure.DialogContracts.Interfaces;

/// <summary>
/// Shows the dialogs of a new object, of the properties and of the application settings.
/// </summary>
public interface IDialogService
{
	#region Methods
	/// <summary>
	/// Displays the entity creation dialog, headed by the folder the object goes to, or by the main list when
	/// <paramref name="folderName" /> is <c>null</c>.
	/// </summary>
	Task<EntityCreationResult?> ShowEntityCreationAsync(string? folderName, CancellationToken token = default);

	/// <summary>
	/// Shows a properties dialog headed by the name of its object; the task ends when the dialog closes.
	/// </summary>
	Task ShowPropertiesAsync(string name, IEnumerable<PropertyDescription> properties);

	/// <summary>
	/// Shows application settings.
	/// </summary>
	Task ShowSettingsAsync();
	#endregion
}
