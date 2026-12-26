using System.Text.Json.Nodes;

namespace DataOrganizer.Build;

/// <summary>
/// A mutant of a report of Stryker.
/// </summary>
/// <param name="Node">The mutant in the report; changes go into the report.</param>
/// <param name="IsFlip">Whether the mutant flips the flag of ConfigureAwait.</param>
internal sealed record ReportedMutant(JsonObject Node, bool IsFlip)
{
	#region Properties
	/// <summary>
	/// Gets the status of the mutant, such as Killed or Survived.
	/// </summary>
	public string Status => Node["status"]!.GetValue<string>();
	#endregion
}
