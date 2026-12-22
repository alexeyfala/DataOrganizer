using System;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Writes the documentation comment id of a method or a type of a loaded assembly in the form Roslyn gives its
/// declaration.
/// </summary>
internal static class DocumentationIdWriter
{
	#region Data
	/// <summary>
	/// Name of an explicit conversion operator, whose id ends with its return type.
	/// </summary>
	private const string ExplicitConversionName = "op_Explicit";

	/// <summary>
	/// Name of an implicit conversion operator, whose id ends with its return type.
	/// </summary>
	private const string ImplicitConversionName = "op_Implicit";
	#endregion

	#region Methods
	/// <summary>
	/// Writes the id of a method that is a definition, not a constructed generic one.
	/// </summary>
	public static string Write(MethodInfo method)
	{
		StringBuilder id = new("M:");

		AppendDeclaredType(id, method.DeclaringType!);

		id
			.Append('.')
			.Append(method.Name);

		if (method.IsGenericMethodDefinition)
		{
			id
				.Append("``")
				.Append(method.GetGenericArguments().Length);
		}

		ParameterInfo[] parameters = method.GetParameters();

		if (parameters.Length > 0)
		{
			id.Append('(');

			for (int i = 0; i < parameters.Length; i++)
			{
				if (i > 0)
				{
					id.Append(',');
				}

				AppendType(id, parameters[i].ParameterType);
			}

			id.Append(')');
		}

		if (method.Name is ExplicitConversionName or ImplicitConversionName)
		{
			id.Append('~');

			AppendType(id, method.ReturnType);
		}

		return id.ToString();
	}

	/// <summary>
	/// Writes the id of a type that is a definition, not a constructed generic one.
	/// </summary>
	public static string WriteType(Type type)
	{
		StringBuilder id = new("T:");

		AppendDeclaredType(id, type);

		return id.ToString();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Appends the name of a type as its declaration gives it, after the names of the types around it.
	/// </summary>
	private static void AppendDeclaredType(StringBuilder id, Type type)
	{
		if (type.DeclaringType is { } outer)
		{
			AppendDeclaredType(id, outer);

			id.Append('.');
		}
		else if (!string.IsNullOrEmpty(type.Namespace))
		{
			id
				.Append(type.Namespace)
				.Append('.');
		}

		id.Append(type.Name);
	}

	/// <summary>
	/// Appends the name of a named type of a parameter with its type arguments; returns how many of the arguments it and
	/// the types around it take.
	/// </summary>
	private static int AppendNamedType(
		StringBuilder id,
		Type type,
		Type[] arguments)
	{
		int used = 0;

		if (type.DeclaringType is { } outer)
		{
			used = AppendNamedType(id, outer, arguments);

			id.Append('.');
		}
		else if (!string.IsNullOrEmpty(type.Namespace))
		{
			id
				.Append(type.Namespace)
				.Append('.');
		}

		int tick = type.Name.IndexOf('`', StringComparison.Ordinal);

		if (tick < 0)
		{
			id.Append(type.Name);

			return used;
		}

		int count = int.Parse(type.Name.AsSpan(tick + 1), CultureInfo.InvariantCulture);

		id
			.Append(type.Name.AsSpan(0, tick))
			.Append('{');

		for (int i = used; i < used + count; i++)
		{
			if (i > used)
			{
				id.Append(',');
			}

			AppendType(id, arguments[i]);
		}

		id.Append('}');

		return used + count;
	}

	/// <summary>
	/// Appends the name of the type of a parameter.
	/// </summary>
	private static void AppendType(StringBuilder id, Type type)
	{
		if (type.IsByRef)
		{
			AppendType(id, type.GetElementType()!);

			id.Append('@');
		}
		else if (type.IsPointer)
		{
			AppendType(id, type.GetElementType()!);

			id.Append('*');
		}
		else if (type.IsArray)
		{
			AppendType(id, type.GetElementType()!);

			id.Append(type.IsSZArray ? "[]" : $"[{string.Join(',', Enumerable.Repeat("0:", type.GetArrayRank()))}]");
		}
		else if (type.IsGenericParameter)
		{
			id
				.Append(type.DeclaringMethod is null ? "`" : "``")
				.Append(type.GenericParameterPosition);
		}
		else
		{
			AppendNamedType(id, type, type.IsGenericType ? type.GetGenericArguments() : []);
		}
	}
	#endregion
}
