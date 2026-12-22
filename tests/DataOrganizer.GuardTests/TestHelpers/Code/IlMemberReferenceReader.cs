using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using Microsoft.CodeAnalysis;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Reads from the metadata of a compiled assembly the members of types of other assemblies it names: in its code and its
/// compiled markup. A constant is no member reference: the compiler copies its value.
/// </summary>
internal static class IlMemberReferenceReader
{
	#region Methods
	/// <summary>
	/// Creates the references that the metadata of another assembly holds for a member declared in the given assembly:
	/// one for a method, a constructor or a field, one per accessor for a property or an event.
	/// </summary>
	public static IEnumerable<ReferencedMember> CreateReferences(string assemblyName, ISymbol member)
	{
		ReferencedType type = IlTypeReferenceReader.CreateReference(assemblyName, member.ContainingType);

		ISymbol?[] parts = member switch
		{
			IPropertySymbol property => [property.GetMethod, property.SetMethod],
			IEventSymbol @event => [@event.AddMethod, @event.RemoveMethod],
			_ => [member]
		};

		return parts
			.OfType<ISymbol>()
			.Select(x => new ReferencedMember(type, x.MetadataName));
	}

	/// <summary>
	/// Reads the members of types of other assemblies that the image of an assembly names, a member of a generic type
	/// through its definition; members of nested types are left out. The stream stays open and is read while the result
	/// is enumerated.
	/// </summary>
	public static IEnumerable<ReferencedMember> ReadMembers(Stream image)
	{
		using PEReader reader = new(image, PEStreamOptions.LeaveOpen);

		MetadataReader metadata = reader.GetMetadataReader();

		foreach (MemberReferenceHandle handle in metadata.MemberReferences)
		{
			MemberReference reference = metadata.GetMemberReference(handle);

			if (ReadParent(metadata, reference.Parent) is { } type)
			{
				yield return new(type, metadata.GetString(reference.Name));
			}
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Reads the generic type that a type specification instantiates; <see langword="null" /> for a specification of
	/// another kind, such as an array.
	/// </summary>
	private static ReferencedType? ReadGenericType(MetadataReader metadata, TypeSpecificationHandle handle)
	{
		BlobReader signature = metadata.GetBlobReader(metadata.GetTypeSpecification(handle).Signature);

		if (signature.ReadSignatureTypeCode() != SignatureTypeCode.GenericTypeInstance)
		{
			return null;
		}

		// The kind of the generic type, a class or a value type, comes before it.
		signature.ReadByte();

		EntityHandle generic = signature.ReadTypeHandle();

		return generic.Kind == HandleKind.TypeReference
			? IlTypeReferenceReader.ReadType(metadata, (TypeReferenceHandle)generic)
			: null;
	}

	/// <summary>
	/// Reads the type of another assembly that declares a member reference; <see langword="null" /> for a parent of
	/// another kind.
	/// </summary>
	private static ReferencedType? ReadParent(MetadataReader metadata, EntityHandle parent)
	{
		return parent.Kind switch
		{
			HandleKind.TypeReference => IlTypeReferenceReader.ReadType(metadata, (TypeReferenceHandle)parent),
			HandleKind.TypeSpecification => ReadGenericType(metadata, (TypeSpecificationHandle)parent),
			_ => null
		};
	}
	#endregion
}
