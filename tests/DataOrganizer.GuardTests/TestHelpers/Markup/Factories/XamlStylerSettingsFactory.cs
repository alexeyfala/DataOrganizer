using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;

namespace DataOrganizer.GuardTests.TestHelpers.Markup.Factories;

/// <summary>
/// Creates settings of XAML Styler for the tests of the guards.
/// </summary>
internal static class XamlStylerSettingsFactory
{
	#region Methods
	/// <summary>
	/// Creates the settings the guards check the markup by, with the lists of <c>Settings.XamlStyler</c>.
	/// </summary>
	public static XamlStylerSettings CreateSettings()
	{
		return new()
		{
			AttributeIndentation = 0,
			AttributeIndentationStyle = "Spaces",
			AttributeOrderingRuleGroups =
			[
				"x:Class",
				"xmlns, xmlns:x",
				"xmlns:*",
				"x:Key, Key, x:Name, Name, x:Uid, Uid, Title",
				"Grid.Row, Grid.RowSpan, Grid.Column, Grid.ColumnSpan, Canvas.Left, Canvas.Top, Canvas.Right, Canvas.Bottom",
				"Width, Height, MinWidth, MinHeight, MaxWidth, MaxHeight",
				"Margin, Padding, HorizontalAlignment, VerticalAlignment, HorizontalContentAlignment, VerticalContentAlignment, Panel.ZIndex",
				"*:*, *",
				"PageSource, PageIndex, Offset, Color, TargetName, Property, Value, StartPoint, EndPoint",
				"mc:Ignorable, d:IsDataSource, d:LayoutOverrides, d:IsStaticText",
				"Storyboard.*, From, To, Duration"
			],
			AttributesTolerance = 1,
			CommentPadding = 2,
			EnableAttributeReordering = true,
			FirstLineAttributes = string.Empty,
			FormatMarkupExtension = true,
			IgnoreDesignTimeReferencePrefix = false,
			IndentWithTabs = true,
			KeepFirstAttributeOnSameLine = false,
			MaxAttributesPerLine = 1,
			NewlineExemptionElements = "RadialGradientBrush, GradientStop, LinearGradientBrush, ScaleTransform, SkewTransform, RotateTransform, TranslateTransform, Trigger, Condition, Setter",
			NoNewLineMarkupExtensions = "x:Bind, Binding",
			OrderAttributesByName = true,
			PutEndingBracketOnNewLine = false,
			RemoveDesignTimeReferences = false,
			RemoveEndingTagOfEmptyElement = true,
			ReorderCanvasChildren = false,
			ReorderGridChildren = false,
			RootElementLineBreakRule = "Default",
			SpaceBeforeClosingSlash = true,
			SuppressProcessing = false,
			ThicknessAttributes = "Margin, Padding, BorderThickness, ThumbnailClipMargin",
			ThicknessSeparator = "Comma"
		};
	}
	#endregion
}
