using DataOrganizer.GuardTests.TestHelpers.Code;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace DataOrganizer.GuardTests.TestHelpers.Markup;

/// <summary>
/// Reads the code that the compiler of the markup writes into an assembly.
/// </summary>
internal static class CompiledMarkupReader
{
	#region Data
	/// <summary>
	/// Start of the name of a nested class that builds the contents of a template.
	/// </summary>
	private const string ClosurePrefix = "XamlClosure_";

	/// <summary>
	/// Namespace of the types that serve every markup file or hold the ones without a class of their own.
	/// </summary>
	private const string GeneratedNamespace = "CompiledAvaloniaXaml";

	/// <summary>
	/// Start of the name of a method that builds an object of a class from its markup.
	/// </summary>
	private const string PopulatePrefix = "!XamlIl";
	#endregion

	#region Methods
	/// <summary>
	/// Enumerates the methods that the compiled markup of an assembly calls, takes as a delegate or loads as a handle,
	/// each as declared; a binding calls the accessors of the properties of its path.
	/// </summary>
	public static IEnumerable<MethodInfo> ReadCalledMethods(Assembly assembly) => IlCallReader.ReadMethodsCalledBy(assembly, IsMarkup);
	#endregion

	#region Helpers
	/// <summary>
	/// Tells whether the compiler of the markup wrote a method.
	/// </summary>
	private static bool IsMarkup(MethodBase method)
	{
		return method.DeclaringType!.Namespace == GeneratedNamespace
			|| method.DeclaringType.Name.StartsWith(ClosurePrefix, StringComparison.Ordinal)
			|| method.Name.StartsWith(PopulatePrefix, StringComparison.Ordinal);
	}
	#endregion
}
