using Avalonia.LogicalTree;
using DataOrganizer.UI.Controls.Text;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.TestHelpers;

/// <summary>
/// Access to the lower half of a split editor by its name.
/// </summary>
internal static class SplitDocumentEditorExtensions
{
	#region Data
	/// <summary>
	/// Name of the editor of the lower half.
	/// </summary>
	public const string SecondaryEditorName = "SecondaryEditor";
	#endregion

	#region Methods
	/// <summary>
	/// Returns the editor of the lower half; <c>null</c> until the first split.
	/// </summary>
	public static DocumentTextEditor? FindSecondaryEditor(this SplitDocumentEditor editor)
	{
		return editor
			.GetLogicalDescendants()
			.OfType<DocumentTextEditor>()
			.SingleOrDefault(static x => x.Name == SecondaryEditorName);
	}
	#endregion
}
