using DataOrganizer.Database.Repository.Dto;
using DataOrganizer.Infrastructure.DialogContracts.Dto;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DataOrganizer.Infrastructure.DialogContracts.Interfaces;

/// <summary>
/// Asks the user for the hotkeys of a file.
/// </summary>
public interface IHotkeysPrompt
{
	#region Methods
	/// <summary>
	/// Displays the hotkey editor headed by the name of the file.
	/// </summary>
	Task<EditingHotkeysResult> EditHotkeysAsync(string name, IEnumerable<KeyStroke> initialHotkeys);
	#endregion
}
