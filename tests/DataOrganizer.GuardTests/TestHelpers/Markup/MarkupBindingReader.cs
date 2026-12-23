using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Markup;

/// <summary>
/// Reads the bindings of a markup document: the markup extensions in attribute values and the binding elements.
/// </summary>
internal static class MarkupBindingReader
{
	#region Data
	/// <summary>
	/// Member of a binding that holds its mode.
	/// </summary>
	private const string ModeName = "Mode";

	/// <summary>
	/// Element of a binding that combines the bindings inside it for the property around it.
	/// </summary>
	private const string MultiBindingName = "MultiBinding";

	/// <summary>
	/// Member of a binding that holds its path, which may also come as its first positional argument.
	/// </summary>
	private const string PathName = "Path";

	/// <summary>
	/// Element of a setter of a style.
	/// </summary>
	private const string SetterName = "Setter";

	/// <summary>
	/// Attribute of a setter that names the property it sets.
	/// </summary>
	private const string SetterPropertyName = "Property";

	/// <summary>
	/// Member of a setter that holds the value it gives its property.
	/// </summary>
	private const string SetterValueName = "Value";

	/// <summary>
	/// Types of a binding, as a markup extension and as an element.
	/// </summary>
	private static readonly string[] BindingTypeNames = ["Binding", "CompiledBinding", MultiBindingName, "ReflectionBinding", "TemplateBinding"];

	/// <summary>
	/// Members of a binding that name its source.
	/// </summary>
	private static readonly string?[] SourceNames = ["ElementName", "RelativeSource", "Source"];
	#endregion

	#region Methods
	/// <summary>
	/// Enumerates the bindings of a document in the order of the source.
	/// </summary>
	public static IEnumerable<MarkupBinding> Read(XDocument document)
	{
		foreach (XElement element in document.Descendants())
		{
			if (BindingTypeNames.Contains(element.Name.LocalName))
			{
				yield return new()
				{
					HasSource = element.Attributes().Any(static x => SourceNames.Contains(x.Name.LocalName)),
					Line = ((IXmlLineInfo)element).LineNumber,
					Mode = element.Attribute(ModeName)?.Value,
					Path = element.Attribute(PathName)?.Value,
					Target = FindElementTarget(element),
					TypeName = element.Name.LocalName
				};
			}

			foreach (XAttribute attribute in element.Attributes())
			{
				if (MarkupExtensionParser.Parse(attribute.Value) is not { } extension || !BindingTypeNames.Contains(extension.TypeName))
				{
					continue;
				}

				yield return new()
				{
					HasSource = extension.Arguments.Any(static x => SourceNames.Contains(x.Name)),
					Line = ((IXmlLineInfo)attribute).LineNumber,
					Mode = extension.Arguments.FirstOrDefault(static x => x.Name == ModeName)?.Literal,
					Path = extension.Arguments.FirstOrDefault(static x => x.Name is null or PathName)?.Literal,
					Target = FindTarget(element, attribute.Name.LocalName),
					TypeName = extension.TypeName
				};
			}
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Finds the property that a binding element sets: the one of the property element or of the setter around it,
	/// a multi-binding between them passed over; <see langword="null" /> when neither holds it.
	/// </summary>
	private static string? FindElementTarget(XElement binding)
	{
		XElement? holder = binding.Parent;

		if (holder?.Name.LocalName == MultiBindingName)
		{
			holder = holder.Parent;
		}

		if (holder is null)
		{
			return null;
		}

		if (holder.Name.LocalName == SetterName)
		{
			return FindSetterTarget(holder);
		}

		// A property element is named after its owner and its property, as Owner.Property.
		return holder.Name.LocalName.Contains('.', StringComparison.Ordinal)
			? FindTarget(holder.Parent, holder.Name.LocalName)
			: null;
	}

	/// <summary>
	/// Finds the property a setter sets; <see langword="null" /> when it names none.
	/// </summary>
	private static string? FindSetterTarget(XElement setter)
	{
		return setter.Attribute(SetterPropertyName)?.Value is { } property ? GetPropertyName(property) : null;
	}

	/// <summary>
	/// Finds the property that the value of a member of an element sets: the member itself, or the property of the setter
	/// whose value it is.
	/// </summary>
	private static string? FindTarget(XElement? element, string memberName)
	{
		string name = GetPropertyName(memberName);

		return element?.Name.LocalName == SetterName && name == SetterValueName
			? FindSetterTarget(element)
			: name;
	}

	/// <summary>
	/// Gets the name of a property without the owner that an attached or a qualified name puts before its last dot.
	/// </summary>
	private static string GetPropertyName(string name) => name[(name.LastIndexOf('.', StringComparison.Ordinal) + 1)..];
	#endregion
}
