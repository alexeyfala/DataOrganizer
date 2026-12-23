using DataOrganizer.Infrastructure.AppUpdates.Dto;
using System.Threading.Tasks;

namespace DataOrganizer.Infrastructure.AppUpdates.Interfaces;

/// <summary>
/// Checks whether a newer application version is available.
/// </summary>
internal interface IUpdateCheckService
{
	#region Methods
	/// <summary>
	/// Determines whether a newer application version is available.
	/// </summary>
	Task<UpdateCheckResult> CheckAsync();
	#endregion
}
