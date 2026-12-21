using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;
using System.Collections.Generic;
using System.Xml.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Markup;

/// <summary>
/// Tests of <see cref="MarkupStaticReader" /> type.
/// </summary>
[TestFixture]
internal sealed class MarkupStaticReaderTests
{
	#region Methods
	/// <summary>
	/// <see cref="MarkupStaticReader.EnumerateMembers" />: each member that <c>x:Static</c> reads is found with the name of
	/// its type, without the prefix.
	/// </summary>
	[TestCaseSource(nameof(StaticSamples))]
	public void EnumerateMembers_Finds_The_Static_Members(string markup, MarkupStaticMember expected)
	{
		// Act
		MarkupStaticMember[] found = [.. MarkupStaticReader.EnumerateMembers(XDocument.Parse(markup))];

		// Assert
		found
			.Should()
			.Equal(expected);
	}

	/// <summary>
	/// <see cref="MarkupStaticReader.EnumerateMembers" />: markup without <c>x:Static</c> gives no member.
	/// </summary>
	[TestCaseSource(nameof(NoStaticSamples))]
	public void EnumerateMembers_Leaves_Out_Other_Markup(string markup)
	{
		// Act
		MarkupStaticMember[] found = [.. MarkupStaticReader.EnumerateMembers(XDocument.Parse(markup))];

		// Assert
		found
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Samples without <c>x:Static</c>.
	/// </summary>
	private static IEnumerable<TestCaseData> NoStaticSamples()
	{
		yield return new TestCaseData("<TextBlock Text=\"Strings.Close\" />")
			.SetName("{m}(value)");

		yield return new TestCaseData("<TextBlock Text=\"{StaticResource Close}\" />")
			.SetName("{m}(resource)");

		yield return new TestCaseData("<TextBlock Text=\"{Binding Close, Mode=OneWay}\" />")
			.SetName("{m}(binding)");
	}

	/// <summary>
	/// Samples paired with the member that <c>x:Static</c> reads in them.
	/// </summary>
	private static IEnumerable<TestCaseData> StaticSamples()
	{
		yield return new TestCaseData("<TextBlock Text=\"{x:Static prop:Strings.Close}\" />", new MarkupStaticMember("Strings", "Close"))
			.SetName("{m}(static member)");

		yield return new TestCaseData("<TextBlock Text=\"{x:Static Member=prop:Strings.Close}\" />", new MarkupStaticMember("Strings", "Close"))
			.SetName("{m}(named static member)");

		yield return new TestCaseData(
			"<TextBlock Text=\"{Binding Name, Mode=OneWay, Converter={x:Static conv:AppConverters.Caption}}\" />",
			new MarkupStaticMember("AppConverters", "Caption"))
			.SetName("{m}(nested static member)");

		yield return new TestCaseData("<TextBlock Text=\"{x:Static Strings.Close}\" />", new MarkupStaticMember("Strings", "Close"))
			.SetName("{m}(type without a prefix)");

		yield return new TestCaseData("<TextBlock Text=\"{x:Static Close}\" />", new MarkupStaticMember(string.Empty, "Close"))
			.SetName("{m}(member without a type)");
	}
	#endregion
}
