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
			new()
			{
				Key = nameof(settings.EnableAttributeReordering),
				Supported = true,
				Value = settings.EnableAttributeReordering
			},
			new()
			{
				Key = nameof(settings.IgnoreDesignTimeReferencePrefix),
				Supported = false,
				Value = settings.IgnoreDesignTimeReferencePrefix
			},
			new()
			{
				Key = nameof(settings.OrderAttributesByName),
				Supported = true,
				Value = settings.OrderAttributesByName
			},
			new()
			{
				Key = nameof(settings.RemoveDesignTimeReferences),
				Supported = false,
				Value = settings.RemoveDesignTimeReferences
			},
			new()
			{
				Key = nameof(settings.ReorderCanvasChildren),
				Supported = false,
				Value = settings.ReorderCanvasChildren
			},
			new()
			{
				Key = nameof(settings.ReorderGridChildren),
				Supported = false,
				Value = settings.ReorderGridChildren
			});
	}

	/// <summary>
	/// Finds the elements of a markup source whose attributes stand out of the order of XAML Styler, each at its first
	/// misplaced attribute.
	/// </summary>
	public static IEnumerable<MarkupViolation> FindViolations(string text, XamlStylerSettings settings)
	{
		OrderRule[] rules = [.. CreateRules(settings.AttributeOrderingRuleGroups)];

		Comparer<MarkupAttribute> comparer = Comparer<MarkupAttribute>.Create((x, y) => Compare(
			GetRule(rules, x.Name),
			x.Name,
			GetRule(rules, y.Name),
			y.Name));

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
	private static int Compare(
		OrderRule x,
		string xName,
		OrderRule y,
		string yName)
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
	private static IEnumerable<OrderRule> CreateRules(string[] groups)
	{
		for (int group = 0; group < groups.Length; group++)
		{
			string[] patterns = XamlStylerNameList.Split(groups[group]);

			for (int priority = 0; priority < patterns.Length; priority++)
			{
				yield return new()
				{
					Group = group + 1,
					Pattern = patterns[priority],
					Priority = priority + 1,
					Score = GetScore(patterns[priority])
				};
			}
		}

		yield return new()
		{
			Group = groups.Length + 1,
			Pattern = "*",
			Priority = 0,
			Score = GetScore("*")
		};
	}

	/// <summary>
	/// Gets the rule that fits a name best: an exact name before one with <c>?</c>, before one with <c>*</c>, before one
	/// that fits any name; the first of equal ones.
	/// </summary>
	private static OrderRule GetRule(OrderRule[] rules, string name)
	{
		return rules
			.Where(x => XamlStylerNameList.IsMatch(x.Pattern, name))
			.MaxBy(static x => x.Score)!;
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

	#region Nested Types
	/// <summary>
	/// A rule of the order: a pattern of attribute names with the group and the place it gives them.
	/// </summary>
	private sealed record OrderRule
	{
		#region Properties
		/// <summary>
		/// Number of the group of the rule, counted from 1.
		/// </summary>
		public required int Group { get; init; }

		/// <summary>
		/// Pattern of the attribute names the rule fits.
		/// </summary>
		public required string Pattern { get; init; }

		/// <summary>
		/// Place of the rule in its group, counted from 1; 0 for the rule that fits any name.
		/// </summary>
		public required int Priority { get; init; }

		/// <summary>
		/// How exactly the pattern fits a name, as <see cref="GetScore" /> gives it.
		/// </summary>
		public required int Score { get; init; }
		#endregion
	}
	#endregion
}
