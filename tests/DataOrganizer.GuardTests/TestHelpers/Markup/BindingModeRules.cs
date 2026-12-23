using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Markup;

/// <summary>
/// The rule of the modes of bindings: a binding to data states its mode, one that is one-way by its nature states none.
/// </summary>
internal static partial class BindingModeRules
{
	#region Data
	/// <summary>
	/// Element of a binding that combines the bindings inside it, always one-way.
	/// </summary>
	private const string MultiBindingName = "MultiBinding";

	/// <summary>
	/// Type of a binding to the templated control, one-way unless it states that it is two-way.
	/// </summary>
	private const string TemplateBindingName = "TemplateBinding";

	/// <summary>
	/// Mode that a template binding may state.
	/// </summary>
	private const string TwoWayName = "TwoWay";
	#endregion

	#region Methods
	/// <summary>
	/// Finds the bindings of a markup source that lack the mode they need or state one they do not need.
	/// </summary>
	public static IEnumerable<MarkupViolation> FindViolations(string text)
	{
		foreach (MarkupBinding binding in MarkupBindingReader.Read(XDocument.Parse(text, LoadOptions.SetLineInfo)))
		{
			bool needsMode = NeedsMode(binding);

			if (needsMode == (binding.Mode is not null))
			{
				continue;
			}

			yield return new(binding.Line, $"{(needsMode ? "a mode" : "no mode")} in {binding.TypeName} of {binding.Target}");
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Tells whether a property takes a command or its parameter.
	/// </summary>
	private static bool IsCommand(string? property)
	{
		return property is not null
			&& (property.EndsWith("Command", StringComparison.Ordinal) || property.EndsWith("CommandParameter", StringComparison.Ordinal));
	}

	/// <summary>
	/// Tells whether a binding gives its source object itself, which leaves no property to write back to.
	/// </summary>
	private static bool IsObject(MarkupBinding binding)
	{
		return binding.Path is { } path ? ObjectRegex().IsMatch(path) : binding.HasSource;
	}

	/// <summary>
	/// Tells whether a binding has to state its mode.
	/// </summary>
	private static bool NeedsMode(MarkupBinding binding)
	{
		return binding.TypeName switch
		{
			MultiBindingName => false,
			TemplateBindingName => binding.Mode == TwoWayName,
			_ => !IsCommand(binding.Target) && !IsObject(binding)
		};
	}

	/// <summary>
	/// Matches a path that ends at an object: <c>#Name</c>, <c>$self</c> or <c>$parent</c> with its type and level.
	/// </summary>
	[GeneratedRegex(@"^(?:#\w+|\$self|\$parent(?:\[[^\]]*\])?)$")]
	private static partial Regex ObjectRegex();
	#endregion
}
