using Avalonia.Controls.Templates;

namespace DataOrganizer.UI.Templates.Selectors;

/// <summary>
/// Template for the content of one kind.
/// </summary>
internal sealed class ContentKindTemplate
{
	#region Properties
	/// <summary>
	/// Kind of the content the template shows.
	/// </summary>
	public object? Kind { get; init; }

	/// <summary>
	/// Template that shows the content.
	/// </summary>
	public IDataTemplate? Template { get; init; }
	#endregion
}
