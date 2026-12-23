using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;
using DataOrganizer.TestSupport.Guards;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Markup;

/// <summary>
/// Reads the static members that <c>x:Static</c> reads in markup.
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
			.SelectMany(MarkupExtensionReader.EnumerateExtensions)
			.Where(static x => x.TypeName == StaticTypeName)
			.Select(static x => x.Arguments.FirstOrDefault(static argument => argument.Name is null or MemberName)?.Literal)
			.OfType<string>()
			.Select(CreateMember);
	}

	/// <summary>
	/// Reads the static members that <c>x:Static</c> reads in the markup of the application project.
	/// </summary>
	public static HashSet<MarkupStaticMember> ReadProjectMembers()
	{
		return
		[
			.. RepositoryFiles
				.EnumerateProjectMarkup()
				.SelectMany(static x => EnumerateMembers(x.Document))
		];
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Creates a static member from its name after its type, the prefix of the type left out.
	/// </summary>
	private static MarkupStaticMember CreateMember(string member)
	{
		int dot = member.LastIndexOf('.', StringComparison.Ordinal);

		string owner = dot < 0 ? string.Empty : member[..dot];

		return new(owner[(owner.IndexOf(':', StringComparison.Ordinal) + 1)..], member[(dot + 1)..]);
	}
	#endregion
}
