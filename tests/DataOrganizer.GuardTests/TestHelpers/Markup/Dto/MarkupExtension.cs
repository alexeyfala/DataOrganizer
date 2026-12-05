namespace DataOrganizer.GuardTests.TestHelpers.Markup.Dto;

/// <summary>
/// A markup extension as XAML Styler reads it: its type and its arguments in the order of the source.
/// </summary>
/// <param name="TypeName">Type as the source writes it, its prefix included.</param>
/// <param name="Arguments">Arguments in the order of the source.</param>
internal sealed record MarkupExtension(string TypeName, MarkupExtensionArgument[] Arguments);
