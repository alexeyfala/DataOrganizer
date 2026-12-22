namespace DataOrganizer.GuardTests.TestHelpers.Code.Dto;

/// <summary>
/// A member of a type of another assembly that the metadata of a compiled assembly names.
/// </summary>
/// <param name="Type">Type that declares the member, a generic one as its definition.</param>
/// <param name="Name">Metadata name of the member: <c>.ctor</c> for a constructor, <c>get_X</c> for an accessor.</param>
internal sealed record ReferencedMember(ReferencedType Type, string Name);
