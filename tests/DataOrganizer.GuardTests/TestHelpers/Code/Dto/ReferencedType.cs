namespace DataOrganizer.GuardTests.TestHelpers.Code.Dto;

/// <summary>
/// A type of another assembly that the metadata of a compiled assembly names.
/// </summary>
/// <param name="AssemblyName">Simple name of the assembly that declares the type.</param>
/// <param name="FullName">Namespace and metadata name of the type, such as <c>System.Collections.Generic.List`1</c>.</param>
internal sealed record ReferencedType(string AssemblyName, string FullName);
