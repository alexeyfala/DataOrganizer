using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Markup;

/// <summary>
/// Reads the names of the properties that a markup document reads: the members of the paths of its bindings, the targets
/// of the bindings that may write back, the members of <c>x:Static</c> and the properties of the conditions of selectors.
/// </summary>
internal static partial class MarkupReadReader
{
	#region Data
	/// <summary>
	/// Member of <c>x:Static</c> that names the static member it reads, which may also come as its positional argument.
	/// </summary>
	private const string MemberName = "Member";

	/// <summary>
	/// Attribute of a style that holds its selector.
	/// </summary>
	private const string SelectorName = "Selector";

	/// <summary>
	/// Type of the markup extension that reads a static member.
	/// </summary>
	private const string StaticTypeName = "x:Static";

	/// <summary>
	/// Modes of a binding that read its target to write the source; a binding without a mode takes the default mode of its
	/// target, which may be one of them.
	/// </summary>
	private static readonly string?[] WritingModes = [null, "TwoWay", "OneWayToSource"];
	#endregion

	#region Methods
	/// <summary>
	/// Enumerates the names of the properties the document reads, each once, without their owners.
	/// </summary>
	public static IEnumerable<string> EnumerateNames(XDocument document)
	{
		IEnumerable<string> bindingNames = MarkupBindingReader
			.Read(document)
			.SelectMany(EnumerateBindingNames);

		IEnumerable<string> attributeNames = document
			.Descendants()
			.SelectMany(static x => x.Attributes())
			.SelectMany(EnumerateAttributeNames);

		return bindingNames
			.Concat(attributeNames)
			.Distinct();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Matches an attached property in a path, its owner and the prefix of the owner before the name.
	/// </summary>
	[GeneratedRegex(@"\([\w:]*\.(?<name>[A-Za-z_]\w*)\)")]
	private static partial Regex AttachedPropertyRegex();

	/// <summary>
	/// Matches the arguments in brackets of a path: an indexer, or the type and the level of <c>$parent</c>.
	/// </summary>
	[GeneratedRegex(@"\[[^\]]*\]")]
	private static partial Regex BracketRegex();

	/// <summary>
	/// Matches a cast in a path: a type in parentheses, its prefix included.
	/// </summary>
	[GeneratedRegex(@"\([\w:]+\)")]
	private static partial Regex CastRegex();

	/// <summary>
	/// Matches the property of a condition of a selector, an attached one by its name without its owner.
	/// </summary>
	[GeneratedRegex(@"\[\(?(?:[\w:|]+\.)?(?<name>[A-Za-z_]\w*)\)?=")]
	private static partial Regex ConditionRegex();

	/// <summary>
	/// Enumerates the names an attribute reads outside its bindings: the members of <c>x:Static</c> in its value, nested
	/// ones included, and the properties of the conditions of a selector.
	/// </summary>
	private static IEnumerable<string> EnumerateAttributeNames(XAttribute attribute)
	{
		if (attribute.Name.LocalName == SelectorName)
		{
			return ConditionRegex()
				.Matches(attribute.Value)
				.Select(static x => x.Groups["name"].Value);
		}

		return MarkupExtensionParser.Parse(attribute.Value) is { } extension
			? EnumerateStaticNames(extension)
			: [];
	}

	/// <summary>
	/// Enumerates the names a binding reads: the members of its path and its target when it may write back.
	/// </summary>
	private static IEnumerable<string> EnumerateBindingNames(MarkupBinding binding)
	{
		IEnumerable<string> pathNames = binding.Path is { } path ? EnumeratePathNames(path) : [];

		return binding.Target is { } target && WritingModes.Contains(binding.Mode)
			? pathNames.Append(target)
			: pathNames;
	}

	/// <summary>
	/// Enumerates the members of a path: the element or the relative source at its start, the types of its casts, its
	/// indexers and the owners of its attached properties left out.
	/// </summary>
	private static IEnumerable<string> EnumeratePathNames(string path)
	{
		string members = BracketRegex().Replace(path.Trim('"', '\''), string.Empty);

		members = SourceRegex().Replace(members, string.Empty);

		members = AttachedPropertyRegex().Replace(members, "${name}");

		members = CastRegex().Replace(members, string.Empty);

		return IdentifierRegex()
			.Matches(members)
			.Select(static x => x.Value);
	}

	/// <summary>
	/// Enumerates the members that <c>x:Static</c> reads in a markup extension and in the ones nested in its arguments.
	/// </summary>
	private static IEnumerable<string> EnumerateStaticNames(MarkupExtension extension)
	{
		IEnumerable<string> nested = extension
			.Arguments
			.Select(static x => x.Extension)
			.OfType<MarkupExtension>()
			.SelectMany(EnumerateStaticNames);

		if (extension.TypeName != StaticTypeName
			|| extension.Arguments.FirstOrDefault(static x => x.Name is null or MemberName)?.Literal is not { } member)
		{
			return nested;
		}

		return nested.Prepend(member[(member.LastIndexOf('.', StringComparison.Ordinal) + 1)..]);
	}

	/// <summary>
	/// Matches a name in a path.
	/// </summary>
	[GeneratedRegex(@"[A-Za-z_]\w*")]
	private static partial Regex IdentifierRegex();

	/// <summary>
	/// Matches the element or the relative source a path starts from: <c>#Name</c>, <c>$self</c> or <c>$parent</c>.
	/// </summary>
	[GeneratedRegex(@"[#$][A-Za-z_]\w*")]
	private static partial Regex SourceRegex();
	#endregion
}
