using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Reactive.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Reads the subscriptions to events by <c>+=</c> and their ends by <c>-=</c>.
/// </summary>
internal static class EventSubscriptionReader
{
	#region Data
	/// <summary>
	/// Operators of System.Reactive whose lambdas add and remove the handler of an event.
	/// </summary>
	private static readonly string[] EventOperators = [nameof(Observable.FromEvent), nameof(Observable.FromEventPattern)];
	#endregion

	#region Methods
	/// <summary>
	/// Finds the assignments that subscribe to an event or end a subscription in the files under the path, every file by
	/// default. A target that does not bind, as a control that the markup names, is an event when it gets a delegate.
	/// </summary>
	public static IEnumerable<AssignmentExpressionSyntax> FindSubscriptions(Compilation compilation, string pathPrefix = "")
	{
		return compilation
			.SyntaxTrees
			.Where(x => x.FilePath.StartsWith(pathPrefix, StringComparison.Ordinal))
			.SelectMany(static x => x.GetRoot().DescendantNodes().OfType<AssignmentExpressionSyntax>())
			.Where(x => (x.IsKind(SyntaxKind.AddAssignmentExpression) || x.IsKind(SyntaxKind.SubtractAssignmentExpression))
				&& IsSubscription(compilation.GetSemanticModel(x.SyntaxTree), x));
	}

	/// <summary>
	/// Tells whether a subscription is made by an observable: it stands in a lambda handed to an operator that turns an
	/// event into an observable.
	/// </summary>
	public static bool IsMadeByObservable(Compilation compilation, AssignmentExpressionSyntax subscription)
	{
		return subscription
			.Ancestors()
			.OfType<AnonymousFunctionExpressionSyntax>()
			.FirstOrDefault() is { Parent: ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax call } }
			&& GetSymbols(compilation.GetSemanticModel(call.SyntaxTree), call)
				.Any(static x => EventOperators.Contains(x.Name) && x.ContainingType.ToDisplayString() == typeof(Observable).FullName);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Gets the symbol an expression binds to, or the candidates when the binding fails.
	/// </summary>
	private static ImmutableArray<ISymbol> GetSymbols(SemanticModel model, ExpressionSyntax expression)
	{
		SymbolInfo info = model.GetSymbolInfo(expression);

		return info.Symbol is { } symbol ? [symbol] : info.CandidateSymbols;
	}

	/// <summary>
	/// Tells whether an expression gives a delegate: a lambda, an anonymous method, a method or a value of a delegate type.
	/// </summary>
	private static bool IsDelegate(SemanticModel model, ExpressionSyntax expression)
	{
		return expression is AnonymousFunctionExpressionSyntax
			|| model.GetMemberGroup(expression).Length > 0
			|| model.GetTypeInfo(expression).Type is { TypeKind: TypeKind.Delegate };
	}

	/// <summary>
	/// Tells whether the target of an assignment is an event.
	/// </summary>
	private static bool IsSubscription(SemanticModel model, AssignmentExpressionSyntax assignment)
	{
		ImmutableArray<ISymbol> targets = GetSymbols(model, assignment.Left);

		return targets.Length == 0
			? IsDelegate(model, assignment.Right)
			: targets.Any(static x => x is IEventSymbol);
	}
	#endregion
}
