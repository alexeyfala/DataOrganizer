using System.Text.RegularExpressions;

namespace DataOrganizer.Build;

/// <summary>
/// Makes the messages of one rule that differ in a few words one kind: each such word becomes a name in quotes.
/// </summary>
internal static partial class SimilarMessages
{
	#region Methods
	/// <summary>
	/// Gives the findings in their order, the messages of each such group rewritten.
	/// </summary>
	public static IReadOnlyList<Finding> Merge(IReadOnlyList<Finding> findings)
	{
		// Messages of one rule with as many words form a group.
		Dictionary<string, int[]?> varyingByGroup = findings
			.GroupBy(GroupKey, StringComparer.OrdinalIgnoreCase)
			.ToDictionary(static x => x.Key, FindVaryingWords, StringComparer.OrdinalIgnoreCase);

		return [.. findings.Select(x => varyingByGroup[GroupKey(x)] is { } varying ? x with { Text = Rewrite(x, varying) } : x)];
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Gives the positions of the words in which the messages of a group differ, or null when the group has one kind
	/// of message or its messages differ in more than a third of their words, which keeps them apart.
	/// </summary>
	private static int[]? FindVaryingWords(IEnumerable<Finding> group)
	{
		string[][] words =
		[
			.. group
				.Select(static x => x.Template)
				.Distinct(StringComparer.OrdinalIgnoreCase)
				.Select(static x => x.Split(' '))
		];

		if (words.Length < 2)
		{
			return null;
		}

		int count = words[0].Length;

		int[] varying = [.. Enumerable.Range(0, count).Where(i => words.Select(x => x[i]).Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1)];

		return varying.Length * 3 > count ? null : varying;
	}

	/// <summary>
	/// Gives the key of the group of a finding: its rule and the number of words of its message.
	/// </summary>
	private static string GroupKey(Finding finding)
	{
		return $"{finding.Rule}|{finding.Template.Split(' ').Length}";
	}

	/// <summary>
	/// Rewrites a message with each varying word as a name in quotes.
	/// </summary>
	private static string Rewrite(Finding finding, int[] varying)
	{
		Queue<string> names = new(finding.Names);

		string[] words = finding.Template.Split(' ');

		for (int i = 0; i < words.Length; i++)
		{
			string word = words[i];

			bool isName = word.Contains(ReportPatterns.HiddenName, StringComparison.Ordinal);

			// The names the template hides come back in their order.
			for (int at = word.IndexOf(ReportPatterns.HiddenName, StringComparison.Ordinal); at >= 0; at = word.IndexOf(ReportPatterns.HiddenName, StringComparison.Ordinal))
			{
				word = $"{word[..at]}{names.Dequeue()}{word[(at + ReportPatterns.HiddenName.Length)..]}";
			}

			// A varying word becomes a name; one that is a name already stays as it is.
			Match parts = WordTailRegex().Match(word);

			words[i] = varying.Contains(i) && !isName ? $"'{parts.Groups["core"].Value}'{parts.Groups["tail"].Value}" : word;
		}

		return string.Join(' ', words);
	}

	/// <summary>
	/// A word and the punctuation at its end; a closing parenthesis is punctuation only in a word without an opening
	/// one, so Method() keeps both.
	/// </summary>
	[GeneratedRegex(@"^(?<core>[^(]*?)(?<tail>[.,;:)]*)$|^(?<core>.*?)(?<tail>[.,;:]*)$")]
	private static partial Regex WordTailRegex();
	#endregion
}
