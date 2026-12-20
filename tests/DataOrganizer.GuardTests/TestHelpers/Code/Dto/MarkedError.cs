using Microsoft.CodeAnalysis.Text;

namespace DataOrganizer.GuardTests.TestHelpers.Code.Dto;

/// <summary>
/// A compiler error that a sample of code holds on purpose, or that its compilation reports.
/// </summary>
/// <param name="Id">Code of the error, as <c>CS0103</c>.</param>
/// <param name="Span">Place of the error in the text of the sample.</param>
internal sealed record MarkedError(string Id, TextSpan Span);
