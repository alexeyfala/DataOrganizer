using AvaloniaEdit.Document;
using DataOrganizer.Documents.TextProcessing.Dto;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers;

/// <summary>
/// Lines of the blocks that fold in a document.
/// </summary>
internal static class FoldingLines
{
	#region Methods
	/// <summary>
	/// Returns the numbers of the first and the last lines of the blocks.
	/// </summary>
	public static LineRange[] GetLines(TextDocument document, IEnumerable<TextFolding> foldings)
	{
		return [.. foldings.Select(x => new LineRange(
			document.GetLineByOffset(x.StartOffset).LineNumber,
			document.GetLineByOffset(x.EndOffset).LineNumber))];
	}
	#endregion
}
