namespace DataOrganizer.GuardTests.TestHelpers.Markup.Dto;

/// <summary>
/// The settings of XAML Styler in <c>Settings.XamlStyler</c> that shape the markup, named as the file names them.
/// </summary>
internal sealed record XamlStylerSettings
{
	#region Properties
	/// <summary>
	/// Spaces that indent the lines of attributes; 0 indents them one level deeper than the element.
	/// </summary>
	public required int AttributeIndentation { get; init; }

	/// <summary>
	/// How the lines of attributes and markup extensions are indented after the tabs: <c>Spaces</c> or <c>Mixed</c>.
	/// </summary>
	public required string AttributeIndentationStyle { get; init; }

	/// <summary>
	/// Groups of attribute names in their order, each a comma-separated list with DOS wildcards.
	/// </summary>
	public required string[] AttributeOrderingRuleGroups { get; init; }

	/// <summary>
	/// The most attributes an element keeps on the line of its name.
	/// </summary>
	public required int AttributesTolerance { get; init; }

	/// <summary>
	/// Spaces between the text of a one-line comment and its markers.
	/// </summary>
	public required int CommentPadding { get; init; }

	/// <summary>
	/// Whether the attributes of an element are put in order.
	/// </summary>
	public required bool EnableAttributeReordering { get; init; }

	/// <summary>
	/// Comma-separated attributes that stay on the line of the element's name.
	/// </summary>
	public required string FirstLineAttributes { get; init; }

	/// <summary>
	/// Whether the arguments of a markup extension are laid out.
	/// </summary>
	public required bool FormatMarkupExtension { get; init; }

	/// <summary>
	/// Whether the prefix of the design-time namespace is left out when attributes are ordered.
	/// </summary>
	public required bool IgnoreDesignTimeReferencePrefix { get; init; }

	/// <summary>
	/// Whether the markup is indented with tabs.
	/// </summary>
	public required bool IndentWithTabs { get; init; }

	/// <summary>
	/// Whether the first attribute of a broken element stays on the line of its name.
	/// </summary>
	public required bool KeepFirstAttributeOnSameLine { get; init; }

	/// <summary>
	/// The most attributes on one line of a broken element.
	/// </summary>
	public required int MaxAttributesPerLine { get; init; }

	/// <summary>
	/// Comma-separated elements whose attributes stay on one line.
	/// </summary>
	public required string NewlineExemptionElements { get; init; }

	/// <summary>
	/// Comma-separated markup extensions whose arguments stay on one line.
	/// </summary>
	public required string NoNewLineMarkupExtensions { get; init; }

	/// <summary>
	/// Whether attributes of one rule are ordered by name.
	/// </summary>
	public required bool OrderAttributesByName { get; init; }

	/// <summary>
	/// Whether the closing bracket of a broken element takes a line of its own.
	/// </summary>
	public required bool PutEndingBracketOnNewLine { get; init; }

	/// <summary>
	/// Whether the design-time attributes are removed.
	/// </summary>
	public required bool RemoveDesignTimeReferences { get; init; }

	/// <summary>
	/// Whether an element without content loses its end tag.
	/// </summary>
	public required bool RemoveEndingTagOfEmptyElement { get; init; }

	/// <summary>
	/// Whether the children of a canvas are ordered by their place.
	/// </summary>
	public required bool ReorderCanvasChildren { get; init; }

	/// <summary>
	/// Whether the children of a grid are ordered by their row and column.
	/// </summary>
	public required bool ReorderGridChildren { get; init; }

	/// <summary>
	/// How the attributes of the root element are broken: <c>Default</c>, <c>Always</c> or <c>Never</c>.
	/// </summary>
	public required string RootElementLineBreakRule { get; init; }

	/// <summary>
	/// Whether a space goes before the slash of a self-closing element.
	/// </summary>
	public required bool SpaceBeforeClosingSlash { get; init; }

	/// <summary>
	/// Whether XAML Styler leaves the markup as it is.
	/// </summary>
	public required bool SuppressProcessing { get; init; }

	/// <summary>
	/// Comma-separated attributes, with DOS wildcards, whose thickness values are rewritten.
	/// </summary>
	public required string ThicknessAttributes { get; init; }

	/// <summary>
	/// Separator of the parts of a thickness: <c>Comma</c>, <c>Space</c> or <c>None</c> to leave them as they are.
	/// </summary>
	public required string ThicknessSeparator { get; init; }
	#endregion
}
