using System;
using System.Reflection;

namespace DataOrganizer.GuardTests.TestHelpers.Code.Dto;

/// <summary>
/// A call of a method in the compiled code of an assembly.
/// </summary>
/// <param name="Caller">
/// The type whose code calls; a type the compiler writes for a lambda or an asynchronous method is nested in the type
/// of the source.
/// </param>
/// <param name="Method">The method called, as declared.</param>
internal sealed record CompiledCall(Type Caller, MethodInfo Method);
