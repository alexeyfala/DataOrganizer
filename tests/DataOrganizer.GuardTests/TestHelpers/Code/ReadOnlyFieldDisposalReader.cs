using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Reads the calls by which a type disposes its read-only fields.
/// </summary>
internal static class ReadOnlyFieldDisposalReader
{
	#region Methods
	/// <summary>
	/// Finds the calls in the code of a type that dispose a read-only field or hand it to a disposable that disposes it
	/// later.
	/// </summary>
	public static IEnumerable<InvocationExpressionSyntax> FindDisposals(Compilation compilation, INamedTypeSymbol type)
	{
		return type
			.DeclaringSyntaxReferences
			.SelectMany(static x => x.GetSyntax().DescendantNodes().OfType<InvocationExpressionSyntax>())
			.Where(x => IsDisposal(compilation.GetSemanticModel(x.SyntaxTree), x));
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Tells whether a call, plain or conditional, disposes a read-only field.
	/// </summary>
	private static bool IsDisposal(SemanticModel model, InvocationExpressionSyntax call)
	{
		return call.Expression switch
		{
			MemberAccessExpressionSyntax x => IsReleaseMethod(x.Name) && IsReadOnlyField(model, x.Expression),
			MemberBindingExpressionSyntax x => IsReleaseMethod(x.Name)
				&& IsReadOnlyField(model, call.Ancestors().OfType<ConditionalAccessExpressionSyntax>().First().Expression),
			_ => false
		};
	}

	/// <summary>
	/// Tells whether an expression names a read-only field.
	/// </summary>
	private static bool IsReadOnlyField(SemanticModel model, ExpressionSyntax expression)
	{
		return model.GetSymbolInfo(expression).Symbol is IFieldSymbol { IsReadOnly: true };
	}

	/// <summary>
	/// Tells whether a name is one of the methods that dispose the object they are called on.
	/// </summary>
	private static bool IsReleaseMethod(SimpleNameSyntax name)
	{
		return DisposableReleaseReader.ReleaseMethods.Contains(name.Identifier.ValueText);
	}
	#endregion
}
