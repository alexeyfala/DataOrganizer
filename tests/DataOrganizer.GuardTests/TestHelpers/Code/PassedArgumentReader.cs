using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Reads from a compilation the calls of methods and the parameters each call gives a value other than their default.
/// </summary>
internal static class PassedArgumentReader
{
	#region Data
	/// <summary>
	/// Type whose <c>None</c> is the default value of a cancellation token.
	/// </summary>
	private const string CancellationTokenName = "System.Threading.CancellationToken";
	#endregion

	#region Methods
	/// <summary>
	/// Finds the calls in the files whose path starts with <paramref name="pathPrefix" />, every file by default; a call
	/// the compilation cannot bind comes with each method it may mean and the parameters its arguments name, or with its
	/// name only.
	/// </summary>
	public static IEnumerable<MethodCall> FindCalls(Compilation compilation, string pathPrefix = "")
	{
		foreach (SyntaxTree tree in compilation
			.SyntaxTrees
			.Where(x => x.FilePath.StartsWith(pathPrefix, StringComparison.Ordinal)))
		{
			SemanticModel model = compilation.GetSemanticModel(tree);

			foreach (SyntaxNode node in tree.GetRoot().DescendantNodes())
			{
				IEnumerable<MethodCall> calls = node switch
				{
					InvocationExpressionSyntax invocation => ReadInvocation(model, invocation),
					SimpleNameSyntax name when !IsInvoked(name) && !NameofSyntax.IsInside(name) => ReadDelegate(model, name),
					_ => []
				};

				foreach (MethodCall call in calls)
				{
					yield return call;
				}
			}
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Creates a call of a method as declared.
	/// </summary>
	private static MethodCall CreateCall(IMethodSymbol method, IReadOnlyList<int>? passed)
	{
		IMethodSymbol declared = (method.ReducedFrom ?? method).OriginalDefinition;

		return new()
		{
			Method = declared,
			Name = declared.Name,
			Passed = passed
		};
	}

	/// <summary>
	/// Creates a call known only by the name it calls.
	/// </summary>
	private static MethodCall CreateNamedCall(SimpleNameSyntax name)
	{
		return new()
		{
			Method = null,
			Name = name.Identifier.ValueText,
			Passed = null
		};
	}

	/// <summary>
	/// Tells whether a value is the default of its parameter.
	/// </summary>
	private static bool IsDefaultValue(IOperation value, IParameterSymbol parameter)
	{
		IOperation given = value is IConversionOperation { IsImplicit: true } conversion ? conversion.Operand : value;

		return given is IDefaultValueOperation
			|| (parameter.HasExplicitDefaultValue
				&& given.ConstantValue.HasValue
				&& Equals(given.ConstantValue.Value, parameter.ExplicitDefaultValue))
			|| (given is IPropertyReferenceOperation { Property.Name: nameof(CancellationToken.None) } reference
				&& reference.Property.ContainingType.ToDisplayString() == CancellationTokenName);
	}

	/// <summary>
	/// Tells whether a name is the method an invocation calls, alone or after its receiver.
	/// </summary>
	private static bool IsInvoked(SimpleNameSyntax name)
	{
		SyntaxNode callee = name.Parent switch
		{
			MemberAccessExpressionSyntax access when access.Name == name => access,
			MemberBindingExpressionSyntax binding => binding,
			_ => name
		};

		return callee.Parent is InvocationExpressionSyntax invocation && invocation.Expression == callee;
	}

	/// <summary>
	/// Reads the methods a name takes as a delegate.
	/// </summary>
	private static IEnumerable<MethodCall> ReadDelegate(SemanticModel model, SimpleNameSyntax name)
	{
		SymbolInfo info = model.GetSymbolInfo(name);

		return (info.Symbol is { } symbol ? [symbol] : info.CandidateSymbols)
			.OfType<IMethodSymbol>()
			.Where(static x => x.MethodKind is not MethodKind.Constructor)
			.Select(static x => CreateCall(x, passed: null));
	}

	/// <summary>
	/// Reads the call of an invocation; a <c>nameof</c> calls nothing.
	/// </summary>
	private static IEnumerable<MethodCall> ReadInvocation(SemanticModel model, InvocationExpressionSyntax invocation)
	{
		IOperation? operation = model.GetOperation(invocation);

		if (operation is INameOfOperation)
		{
			return [];
		}

		if (operation is IInvocationOperation call)
		{
			return [CreateCall(call.TargetMethod, [.. ReadPassed(call)])];
		}

		SymbolInfo info = model.GetSymbolInfo(invocation);

		IMethodSymbol[] methods = [.. (info.Symbol is { } symbol ? [symbol] : info.CandidateSymbols).OfType<IMethodSymbol>()];

		if (methods.Length > 0)
		{
			return methods.Select(x => CreateCall(x, [.. ReadWritten(x, invocation.ArgumentList)]));
		}

		return invocation.Expression switch
		{
			MemberAccessExpressionSyntax access => [CreateNamedCall(access.Name)],
			MemberBindingExpressionSyntax binding => [CreateNamedCall(binding.Name)],
			SimpleNameSyntax name => [CreateNamedCall(name)],
			_ => []
		};
	}

	/// <summary>
	/// Reads the ordinals of the parameters an invocation gives a value other than their default.
	/// </summary>
	private static IEnumerable<int> ReadPassed(IInvocationOperation call)
	{
		return call
			.Arguments
			.Where(static x => x.Parameter is not null && !IsDefaultValue(x.Value, x.Parameter))
			.Select(static x => x.Parameter!.Ordinal);
	}

	/// <summary>
	/// Reads the ordinals of the parameters of a method that the arguments of an unbound call name; the receiver of
	/// a reduced extension method gives the first one.
	/// </summary>
	private static IEnumerable<int> ReadWritten(IMethodSymbol method, ArgumentListSyntax arguments)
	{
		IMethodSymbol declared = method.ReducedFrom ?? method;

		int position = 0;

		if (method.ReducedFrom is not null)
		{
			yield return position++;
		}

		foreach (ArgumentSyntax argument in arguments.Arguments)
		{
			int ordinal = argument.NameColon is { } nameColon
				? declared
					.Parameters
					.FirstOrDefault(x => x.Name == nameColon.Name.Identifier.ValueText)?
					.Ordinal ?? -1
				: position++;

			if (ordinal >= 0 && ordinal < declared.Parameters.Length)
			{
				yield return ordinal;
			}
		}
	}
	#endregion
}
