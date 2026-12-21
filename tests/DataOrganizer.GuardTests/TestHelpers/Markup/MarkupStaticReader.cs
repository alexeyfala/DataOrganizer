using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Markup;

/// <summary>
/// Reads the static members that <c>x:Static</c> reads in a markup document.
/// </summary>
internal static class MarkupStaticReader
{
	#region Data
	/// <summary>
	/// Member of <c>x:Static</c> that names the static member it reads, which may also come as its positional argument.
	/// </summary>
	private const string MemberName = "Member";

	/// <summary>
	/// Type of the markup extension that reads a static member.
	/// </summary>
	private const string StaticTypeName = "x:Static";
	#endregion

	#region Methods
	/// <summary>
	/// Enumerates the static members that <c>x:Static</c> reads in the attributes of a document, in nested markup
	/// extensions too.
	/// </summary>
	public static IEnumerable<MarkupStaticMember> EnumerateMembers(XDocument document)
	{
		return document
			.Descendants()
			.SelectMany(static x => x.Attributes())
			.Select(static x => MarkupExtensionParser.Parse(x.Value))
			.OfType<MarkupExtension>()
			.SelectMany(EnumerateExtensionMembers);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Enumerates the static members that <c>x:Static</c> reads in a markup extension and in the ones nested in its
	/// arguments.
	/// </summary>
	private static IEnumerable<MarkupStaticMember> EnumerateExtensionMembers(MarkupExtension extension)
	{
		IEnumerable<MarkupStaticMember> nested = extension
			.Arguments
			.Select(static x => x.Extension)
			.OfType<MarkupExtension>()
			.SelectMany(EnumerateExtensionMembers);

		if (extension.TypeName != StaticTypeName
			|| extension.Arguments.FirstOrDefault(static x => x.Name is null or MemberName)?.Literal is not { } member)
		{
			return nested;
		}

		int dot = member.LastIndexOf('.', StringComparison.Ordinal);

		string owner = dot < 0 ? string.Empty : member[..dot];

		return nested.Prepend(new(owner[(owner.IndexOf(':', StringComparison.Ordinal) + 1)..], member[(dot + 1)..]));
	}
	#endregion
}
