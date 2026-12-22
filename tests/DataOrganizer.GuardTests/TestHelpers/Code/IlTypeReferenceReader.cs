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
	public static ReferencedType CreateReference(string assemblyName, INamedTypeSymbol type) => new(assemblyName, GetFullName(type));

	/// <summary>
	/// Gets the full name of a type as metadata names it: its namespace and its metadata name, such as
	/// <c>System.Collections.Generic.List`1</c>.
	/// </summary>
	public static string GetFullName(INamedTypeSymbol type)
	{
		string space = type.ContainingNamespace.IsGlobalNamespace ? string.Empty : type.ContainingNamespace.ToDisplayString();

		return Join(space, type.MetadataName);
	}

	/// <summary>
	/// Reads a type reference of the metadata of an assembly; <see langword="null" /> for a nested type, which is named
	/// through its outer type, and for a type of the same module.
	/// </summary>
	public static ReferencedType? ReadType(MetadataReader metadata, TypeReferenceHandle handle)
	{
		TypeReference reference = metadata.GetTypeReference(handle);

		if (reference.ResolutionScope.Kind != HandleKind.AssemblyReference)
		{
			return null;
		}

		AssemblyReference assembly = metadata.GetAssemblyReference((AssemblyReferenceHandle)reference.ResolutionScope);

		return new(metadata.GetString(assembly.Name), Join(metadata.GetString(reference.Namespace), metadata.GetString(reference.Name)));
	}

	/// <summary>
	/// Reads the outermost types of other assemblies that the image of an assembly names. The stream stays open and is
	/// read while the result is enumerated.
	/// </summary>
	public static IEnumerable<ReferencedType> ReadTypes(Stream image)
	{
		using PEReader reader = new(image, PEStreamOptions.LeaveOpen);

		MetadataReader metadata = reader.GetMetadataReader();

		// A nested type is named through its outer type, which the metadata names too.
		foreach (TypeReferenceHandle handle in metadata.TypeReferences)
		{
			if (ReadType(metadata, handle) is { } type)
			{
				yield return type;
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
