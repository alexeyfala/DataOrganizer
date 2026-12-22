using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Reads from the compiled code of an assembly the classes it builds with <c>new</c> and the methods it calls.
/// </summary>
internal static class IlCallReader
{
	#region Data
	/// <summary>
	/// Members a type declares itself, static or not, public or not.
	/// </summary>
	private const BindingFlags DeclaredMembers = BindingFlags.DeclaredOnly
		| BindingFlags.Instance
		| BindingFlags.Static
		| BindingFlags.Public
		| BindingFlags.NonPublic;

	/// <summary>
	/// First byte of every operation code that takes two bytes.
	/// </summary>
	private const byte TwoByteOpCodePrefix = 0xFE;

	/// <summary>
	/// Operation codes that name a method the code calls or takes as a delegate or a handle.
	/// </summary>
	private static readonly OpCode[] CallOpCodes =
	[
		OpCodes.Call,
		OpCodes.Callvirt,
		OpCodes.Ldftn,
		OpCodes.Ldtoken,
		OpCodes.Ldvirtftn
	];

	/// <summary>
	/// Operation code that builds an object with <c>new</c>.
	/// </summary>
	private static readonly OpCode[] NewObjectOpCodes = [OpCodes.Newobj];

	/// <summary>
	/// Every operation code of the intermediate language, by its value.
	/// </summary>
	private static readonly FrozenDictionary<short, OpCode> OpCodesByValue = typeof(OpCodes)
		.GetFields(BindingFlags.Public | BindingFlags.Static)
		.Select(static x => (OpCode)x.GetValue(null)!)
		.ToFrozenDictionary(static x => x.Value);
	#endregion

	#region Methods
	/// <summary>
	/// Enumerates the classes whose constructors the code of an assembly calls with <c>new</c>, a generic class as its
	/// definition.
	/// </summary>
	public static IEnumerable<Type> ReadBuiltTypes(Assembly assembly)
	{
		return EnumerateMethods(assembly)
			.SelectMany(static x => ReadMethodOperands(x, NewObjectOpCodes))
			.OfType<ConstructorInfo>()
			.Select(static x => x.DeclaringType!)
			.Select(static x => x.IsGenericType ? x.GetGenericTypeDefinition() : x)
			.Distinct();
	}

	/// <summary>
	/// Enumerates the methods, constructors aside, that the code of an assembly calls, takes as a delegate or loads as
	/// a handle, each as declared.
	/// </summary>
	public static IEnumerable<MethodInfo> ReadCalledMethods(Assembly assembly) => ReadMethodsCalledBy(assembly, static _ => true);

	/// <summary>
	/// Enumerates the calls that the code of an assembly makes, as <see cref="ReadCalledMethods" /> reads them, each pair
	/// of a calling type and a method once.
	/// </summary>
	public static IEnumerable<CompiledCall> ReadCalls(Assembly assembly)
	{
		return EnumerateMethods(assembly)
			.SelectMany(static caller => ReadCallees(caller).Select(x => new CompiledCall(caller.DeclaringType!, x)))
			.Distinct();
	}

	/// <summary>
	/// Enumerates the methods that the chosen methods and constructors of an assembly call, as
	/// <see cref="ReadCalledMethods" /> does for all of them.
	/// </summary>
	public static IEnumerable<MethodInfo> ReadMethodsCalledBy(Assembly assembly, Func<MethodBase, bool> isCaller)
	{
		return EnumerateMethods(assembly)
			.Where(isCaller)
			.SelectMany(ReadCallees)
			.Distinct();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Enumerates the methods and the constructors that the types of an assembly declare.
	/// </summary>
	private static IEnumerable<MethodBase> EnumerateMethods(Assembly assembly)
	{
		return assembly
			.GetTypes()
			.SelectMany(static x => x.GetMethods(DeclaredMembers).Concat<MethodBase>(x.GetConstructors(DeclaredMembers)));
	}

	/// <summary>
	/// Enumerates the methods, constructors aside, that the body of a method calls, takes as a delegate or loads as a
	/// handle, each as declared.
	/// </summary>
	private static IEnumerable<MethodInfo> ReadCallees(MethodBase caller)
	{
		return ReadMethodOperands(caller, CallOpCodes)
			.OfType<MethodInfo>()
			.Where(static x => x.DeclaringType is { IsArray: false })
			.Select(static x => (MethodInfo)x.Module.ResolveMethod(x.MetadataToken)!);
	}

	/// <summary>
	/// Enumerates the methods and the constructors that the operations of the given codes in the body of a method name.
	/// </summary>
	private static IEnumerable<MethodBase> ReadMethodOperands(MethodBase method, OpCode[] opCodes)
	{
		byte[] code = method
			.GetMethodBody()?
			.GetILAsByteArray() ?? [];

		int index = 0;

		while (index < code.Length)
		{
			short value = code[index] == TwoByteOpCodePrefix
				? unchecked((short)((TwoByteOpCodePrefix << 8) | code[index + 1]))
				: code[index];

			OpCode opCode = OpCodesByValue[value];

			index += opCode.Size;

			if (opCodes.Contains(opCode)
				&& method.Module.ResolveMember(
					BitConverter.ToInt32(code, index),
					method.DeclaringType!.IsGenericType ? method.DeclaringType.GetGenericArguments() : null,
					method.IsGenericMethod ? method.GetGenericArguments() : null) is MethodBase operand)
			{
				yield return operand;
			}

			index += ReadOperandSize(opCode, code, index);
		}
	}

	/// <summary>
	/// Reads the size in bytes of the operand that follows an operation code.
	/// </summary>
	private static int ReadOperandSize(
		OpCode opCode,
		byte[] code,
		int index)
	{
		return opCode.OperandType switch
		{
			OperandType.InlineNone => 0,
			OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
			OperandType.InlineVar => 2,
			OperandType.InlineI8 or OperandType.InlineR => 8,
			OperandType.InlineSwitch => 4 + (4 * BitConverter.ToInt32(code, index)),
			_ => 4
		};
	}
	#endregion
}
