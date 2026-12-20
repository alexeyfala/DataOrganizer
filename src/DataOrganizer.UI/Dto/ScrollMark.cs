namespace DataOrganizer.UI.Dto;

/// <summary>
/// Mark of the scroll bar margin of a text editor.
/// </summary>
/// <param name="Row">Row of pixels of the mark in the margin.</param>
/// <param name="Line">Number of the first line of the text the mark stands for.</param>
internal readonly record struct ScrollMark(double Row, int Line);
