using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;
using Microsoft.CodeAnalysis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Markup;

/// <summary>
/// Reads the services that the markup takes from the container with the markup extension of the application.
/// </summary>
internal static class MarkupResolveReader
{
	#region Data
	/// <summary>
	/// Member of the markup extension that holds the key of the service.
	/// </summary>
	private const string KeyName = "Key";

	/// <summary>
	/// End of the name of the markup extension, after the prefix of its namespace.
	/// </summary>
	private const string ResolveSuffix = ":Resolve";

	/// <summary>
	/// Member of the markup extension that holds the type of the service, which may also come as its positional argument.
	/// </summary>
	private const string TypeName = "Type";
	#endregion

	#region Methods
	/// <summary>
	/// Finds the services that a document takes; a type the compilation does not declare is left out.
	/// </summary>
	public static IEnumerable<ServiceConsumer> FindConsumers(Compilation compilation, XDocument document)
	{
		foreach (XElement element in document.Descendants())
		{
			foreach (MarkupExtension extension in MarkupExtensionReader
				.EnumerateExtensions(element)
				.Where(static x => x.TypeName.EndsWith(ResolveSuffix, StringComparison.Ordinal)))
			{
				MarkupExtension? type = extension.Arguments.FirstOrDefault(static x => x.Name is null or TypeName)?.Extension;

				if (type?.Arguments.FirstOrDefault()?.Literal is not { } name
					|| MarkupTypeBinder.FindType(compilation, element, name) is not { } service)
				{
					continue;
				}

				MarkupExtensionArgument? key = extension.Arguments.FirstOrDefault(static x => x.Name == KeyName);

				yield return new()
				{
					Holder = null,
					IsKeyed = key is not null,
					Key = key is null ? null : ReadKey(compilation, element, key),
					Location = null,
					Service = service
				};
			}
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Reads a key: a literal, or the constant that <c>x:Static</c> names; <see langword="null" /> for a member that is no
	/// constant of the compilation.
	/// </summary>
	private static object? ReadKey(
		Compilation compilation,
		XElement element,
		MarkupExtensionArgument key)
	{
		if (key.Extension?.Arguments.FirstOrDefault()?.Literal is not { } member)
		{
			return key.Literal;
		}

		int dot = member.LastIndexOf('.', StringComparison.Ordinal);

		return dot < 0
			? null
			: MarkupTypeBinder
				.FindType(compilation, element, member[..dot])?
				.GetMembers(member[(dot + 1)..])
				.OfType<IFieldSymbol>()
				.FirstOrDefault()?
				.ConstantValue;
	}
	#endregion
}
