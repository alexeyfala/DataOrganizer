using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace DataOrganizer.GuardTests.TestHelpers.Markup;

/// <summary>
/// The order XAML Styler gives the attributes of an element: by the group and the place of the first rule that fits
/// each name best, then by name.
/// </summary>
internal static class XamlStylerAttributeOrderRules
{
	#region Methods
	/// <summary>
	/// Names each setting of the order whose value these rules do not follow.
	/// </summary>
	public static string[] FindUnsupportedSettings(XamlStylerSettings settings)
	{
		return XamlStylerSettingsFile.FindUnsupported(
			(nameof(settings.EnableAttributeReordering), settings.EnableAttributeReordering, true),
			(nameof(settings.IgnoreDesignTimeReferencePrefix), settings.IgnoreDesignTimeReferencePrefix, false),
			(nameof(settings.OrderAttributesByName), settings.OrderAttributesByName, true),
			(nameof(settings.RemoveDesignTimeReferences), settings.RemoveDesignTimeReferences, false),
			(nameof(settings.ReorderCanvasChildren), settings.ReorderCanvasChildren, false),
			(nameof(settings.ReorderGridChildren), settings.ReorderGridChildren, false));
	}

	/// <summary>
	/// Finds the elements of a markup source whose attributes stand out of the order of XAML Styler, each at its first
	/// misplaced attribute.
	/// </summary>
	public static IEnumerable<MarkupViolation> FindViolations(string text, XamlStylerSettings settings)
	{
		(string Pattern, int Group, int Priority, int Score)[] rules = [.. CreateRules(settings.AttributeOrderingRuleGroups)];

		Comparer<MarkupAttribute> comparer = Comparer<MarkupAttribute>.Create((x, y) => Compare(GetRule(rules, x.Name), x.Name, GetRule(rules, y.Name), y.Name));

		foreach (MarkupNode element in MarkupSourceReader.Read(text).Where(static x => x.Kind == XmlNodeType.Element))
		{
			MarkupAttribute[] ordered = [.. element.Attributes.Order(comparer)];

			int misplaced = Enumerable
				.Range(0, ordered.Length)
				.FirstOrDefault(i => ordered[i] != element.Attributes[i], -1);

			if (misplaced >= 0)
			{
				yield return new(element.Attributes[misplaced].Line, $"{ordered[misplaced].Name} before {element.Attributes[misplaced].Name}");
			}
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Compares two attributes by the group and the place of their rules, then by name.
	/// </summary>
	private static int Compare((int Group, int Priority) x, string xName, (int Group, int Priority) y, string yName)
	{
		if (x.Group != y.Group)
		{
			return x.Group.CompareTo(y.Group);
		}

		return x.Priority != y.Priority ? x.Priority.CompareTo(y.Priority) : string.CompareOrdinal(xName, yName);
	}

	/// <summary>
	/// Creates a rule for each name of each group, and a last one that fits any name.
	/// </summary>
	private static IEnumerable<(string Pattern, int Group, int Priority, int Score)> CreateRules(string[] groups)
	{
		for (int group = 0; group < groups.Length; group++)
		{
			string[] patterns = XamlStylerNameList.Split(groups[group]);

			for (int priority = 0; priority < patterns.Length; priority++)
			{
				yield return (patterns[priority], group + 1, priority + 1, GetScore(patterns[priority]));
			}
		}

		yield return ("*", groups.Length + 1, 0, GetScore("*"));
	}

	/// <summary>
	/// Gets the group and the place of the rule that fits a name best: an exact name before one with <c>?</c>, before one
	/// with <c>*</c>, before one that fits any name; the first of equal ones.
	/// </summary>
	private static (int Group, int Priority) GetRule((string Pattern, int Group, int Priority, int Score)[] rules, string name)
	{
		(string _, int group, int priority, int _) = rules
			.Where(x => XamlStylerNameList.IsMatch(x.Pattern, name))
			.MaxBy(static x => x.Score);

		return (group, priority);
	}

	/// <summary>
	/// Gets how exactly a pattern fits a name: 1 for a plain name, 0 with <c>?</c>, -1 with <c>*</c>, -2 for any name.
	/// </summary>
	private static int GetScore(string pattern)
	{
		return pattern switch
		{
			"*" or "*:*" => -2,
			_ when pattern.Contains('*', StringComparison.Ordinal) => -1,
			_ when pattern.Contains('?', StringComparison.Ordinal) => 0,
			_ => 1
		};
	}
	#endregion
}
