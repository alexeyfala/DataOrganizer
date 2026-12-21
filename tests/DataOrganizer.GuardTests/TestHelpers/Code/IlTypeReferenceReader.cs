using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using Microsoft.CodeAnalysis;
using System.Collections.Generic;
using System.IO;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Reads from the metadata of a compiled assembly the types of other assemblies it names: in its code, its signatures
/// and its compiled markup. A constant names no type: the compiler copies its value.
/// </summary>
internal static class IlTypeReferenceReader
{
	#region Methods
	/// <summary>
	/// Creates the reference that the metadata of another assembly holds for a type declared in the given assembly.
	/// </summary>
	public static ReferencedType CreateReference(string assemblyName, INamedTypeSymbol type)
	{
		string space = type.ContainingNamespace.IsGlobalNamespace ? string.Empty : type.ContainingNamespace.ToDisplayString();

		return new(assemblyName, Join(space, type.MetadataName));
	}

	/// <summary>
	/// Reads the outermost types of other assemblies that the image of an assembly names. The stream stays open and is
	/// read while the result is enumerated.
	/// </summary>
	public static IEnumerable<ReferencedType> ReadTypes(Stream image)
	{
		using PEReader reader = new(image, PEStreamOptions.LeaveOpen);

		MetadataReader metadata = reader.GetMetadataReader();

		foreach (TypeReferenceHandle handle in metadata.TypeReferences)
		{
			TypeReference reference = metadata.GetTypeReference(handle);

			// A nested type is named through its outer type, which the metadata names too.
			if (reference.ResolutionScope.Kind == HandleKind.AssemblyReference)
			{
				AssemblyReference assembly = metadata.GetAssemblyReference((AssemblyReferenceHandle)reference.ResolutionScope);

				yield return new(metadata.GetString(assembly.Name), Join(metadata.GetString(reference.Namespace), metadata.GetString(reference.Name)));
			}
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Joins a namespace, empty for the global one, and the metadata name of a type.
	/// </summary>
	private static string Join(string space, string name) => space.Length == 0 ? name : $"{space}.{name}";
	#endregion
}
