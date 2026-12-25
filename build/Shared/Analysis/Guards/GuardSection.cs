namespace DataOrganizer.Build;

/// <summary>
/// Writes the guard tests as a section of a Markdown document.
/// </summary>
internal static class GuardSection
{
	#region Methods
	/// <summary>
	/// Lists the lines of the section: a table for each topic, a row for each class with its checks.
	/// </summary>
	/// <param name="guards">Classes of the guards, those of a topic side by side.</param>
	/// <param name="rootLink">Path from the folder of the document to the root of the repository.</param>
	public static IEnumerable<string> Write(IReadOnlyList<GuardClass> guards, string rootLink)
	{
		yield return "## Guards";

		yield return string.Empty;

		yield return $"Classes: {guards.Count}, checks: {guards.Sum(static x => x.Checks.Count)}.";

		yield return string.Empty;

		foreach (IGrouping<string, GuardClass> topic in guards.GroupBy(static x => x.Topic, StringComparer.Ordinal))
		{
			yield return $"### {topic.Key}";

			yield return string.Empty;

			yield return "| Class | Description | Checks |";

			yield return "| --- | --- | --- |";

			foreach (GuardClass guard in topic)
			{
				string checks = string.Join("<br>", guard.Checks.Select(static x => $"• {x}"));

				yield return $"| {MarkdownText.LinkToFile(guard.Name, rootLink, guard.Path)} | {guard.Description} | {checks} |";
			}

			yield return string.Empty;
		}
	}
	#endregion
}
