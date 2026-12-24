namespace DataOrganizer.Build;

/// <summary>
/// Groups the findings by rule, then by kind of message; the names that differ within a kind go to its places.
/// </summary>
internal static class FindingGrouper
{
	#region Methods
	/// <summary>
	/// Groups the findings, the rules sorted by name and the kinds of a rule from the most frequent.
	/// </summary>
	public static IReadOnlyList<RuleGroup> Group(IReadOnlyList<Finding> findings)
	{
		return
		[
			.. SimilarMessages
				.Merge(findings)
				.GroupBy(static x => x.Rule, StringComparer.OrdinalIgnoreCase)
				.OrderBy(static x => x.Key, StringComparer.OrdinalIgnoreCase)
				.Select(ToRuleGroup)
		];
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Makes one kind of message: the message of its first place, with the names that differ between the places
	/// hidden, and the places with those names.
	/// </summary>
	private static MessageKind ToKind(IEnumerable<Finding> kind)
	{
		Finding[] places =
		[
			.. kind
				.OrderBy(static x => x.File, StringComparer.OrdinalIgnoreCase)
				.ThenBy(static x => x.Line)
		];

		Finding first = places[0];

		// Positions of the names that differ between the findings of this kind of message.
		int[] varying =
		[
			.. Enumerable
				.Range(0, first.Names.Count)
				.Where(i => places.Select(x => x.Names.ElementAtOrDefault(i)).Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1)
		];

		int index = -1;

		string message = ReportPatterns.MessageName().Replace(first.Text, x => varying.Contains(++index) ? ReportPatterns.HiddenName : x.Value);

		Place[] placesOfKind =
		[
			.. places.Select(x => new Place
			{
				File = x.File,
				Line = x.Line,
				Names = [.. varying.Select(i => x.Names.ElementAtOrDefault(i) ?? string.Empty)]
			})
		];

		return new MessageKind(message, placesOfKind);
	}

	/// <summary>
	/// Makes the group of one rule.
	/// </summary>
	private static RuleGroup ToRuleGroup(IGrouping<string, Finding> rule)
	{
		MessageKind[] kinds =
		[
			.. rule
				.GroupBy(static x => x.Template, StringComparer.OrdinalIgnoreCase)
				.OrderByDescending(static x => x.Count())
				.Select(ToKind)
		];

		Finding first = rule.First();

		return new RuleGroup
		{
			Count = rule.Count(),
			Id = first.Id,
			Kinds = kinds,
			Level = first.Level,
			Rule = rule.Key
		};
	}
	#endregion
}
