using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Disposables;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Reads from the syntax of a type whether it creates the value of a member and whether it releases that value.
/// </summary>
internal static class DisposableReleaseReader
{
	#region Properties
	/// <summary>
	/// Methods that dispose the object they are called on, or hand it to a disposable that disposes it later.
	/// </summary>
	public static IReadOnlyCollection<string> ReleaseMethods { get; } = ["Dispose", "DisposeAsync", "DisposeWith"];
	#endregion

	#region Methods
	/// <summary>
	/// Finds the declaration of a member of a type: the variable of a field, or a property.
	/// </summary>
	public static SyntaxNode? FindDeclaration(IReadOnlyCollection<TypeDeclarationSyntax> parts, string memberName)
	{
		return EnumerateNodes(parts).FirstOrDefault(x => x switch
		{
			VariableDeclaratorSyntax { Parent.Parent: FieldDeclarationSyntax } variable => variable.Identifier.Text == memberName,
			PropertyDeclarationSyntax property => property.Identifier.Text == memberName,
			_ => false
		});
	}

	/// <summary>
	/// Tells whether a type creates the value of a member: it assigns the member a new object, a collection or the result
	/// of a call, directly or through a local, and not only a parameter, another member, <c>null</c> or <c>default</c>.
	/// </summary>
	public static bool IsOwned(IReadOnlyCollection<TypeDeclarationSyntax> parts, string memberName)
	{
		return EnumerateAssignedValues(parts, memberName).Any(IsCreated);
	}

	/// <summary>
	/// Tells whether a type releases the value of a member anywhere in its code: it disposes the member, directly or
	/// through a local, hands it to <c>DisposeWith</c>, to a composite disposable of the type, to a <c>using</c> or to
	/// <c>Interlocked.Exchange</c>, clears a composite disposable or empties a serial one.
	/// </summary>
	public static bool IsReleased(
		IReadOnlyCollection<TypeDeclarationSyntax> parts,
		string memberName,
		Type memberType,
		IReadOnlyCollection<string> compositeNames)
	{
		SyntaxNode[] nodes = [.. EnumerateNodes(parts)];

		return nodes.Any(x => IsRelease(x, memberName, memberType) || IsAddedToComposite(x, memberName, compositeNames))
			|| EnumerateAssignedValues(parts, memberName).Any(IsHandedToDisposable)
			|| nodes.Any(x => IsReleasedThroughAlias(x, memberName, memberType));
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Enumerates the values a type assigns to a member: its initializer, the right side of an assignment, the value that
	/// <c>Interlocked.Exchange</c> puts in.
	/// </summary>
	private static IEnumerable<ExpressionSyntax> EnumerateAssignedValues(IReadOnlyCollection<TypeDeclarationSyntax> parts, string memberName)
	{
		foreach (SyntaxNode node in EnumerateNodes(parts))
		{
			ExpressionSyntax? value = node switch
			{
				VariableDeclaratorSyntax { Parent.Parent: FieldDeclarationSyntax, Initializer: { } initializer } x
					when x.Identifier.Text == memberName => initializer.Value,
				PropertyDeclarationSyntax { Initializer: { } initializer } x when x.Identifier.Text == memberName => initializer.Value,
				AssignmentExpressionSyntax x when IsAssignment(x) && IsReferenceTo(x.Left, memberName) => x.Right,
				InvocationExpressionSyntax { ArgumentList.Arguments: [_, { } second, ..] } x
					when IsInterlocked(x, "Exchange", memberName) => second.Expression,
				_ => null
			};

			if (value is not null)
			{
				yield return value;
			}
		}
	}

	/// <summary>
	/// Enumerates the nodes of the parts of a type, without the nodes of the types declared inside it.
	/// </summary>
	private static IEnumerable<SyntaxNode> EnumerateNodes(IReadOnlyCollection<TypeDeclarationSyntax> parts)
	{
		return parts.SelectMany(static part => part.DescendantNodes(x => x == part || x is not BaseTypeDeclarationSyntax));
	}

	/// <summary>
	/// Finds the value a local of the member around an identifier starts with, or nothing for a parameter, a member, or
	/// a local of a <c>using</c>, which owns its value.
	/// </summary>
	private static ExpressionSyntax? FindLocalValue(IdentifierNameSyntax identifier)
	{
		return identifier
			.FirstAncestorOrSelf<MemberDeclarationSyntax>()?
			.DescendantNodes()
			.OfType<VariableDeclaratorSyntax>()
			.FirstOrDefault(x => x.Parent?.Parent is LocalDeclarationStatementSyntax statement
				&& !statement.UsingKeyword.IsKind(SyntaxKind.UsingKeyword)
				&& x.Identifier.Text == identifier.Identifier.Text)?
			.Initializer?
			.Value;
	}

	/// <summary>
	/// Tells whether a node adds a member to a composite disposable of the type, which disposes it with itself.
	/// </summary>
	private static bool IsAddedToComposite(
		SyntaxNode node,
		string memberName,
		IReadOnlyCollection<string> compositeNames)
	{
		return node is InvocationExpressionSyntax
		{
			Expression: MemberAccessExpressionSyntax { Name.Identifier.Text: "Add" } access,
			ArgumentList.Arguments: [{ } argument]
		}
			&& compositeNames.Any(x => IsReferenceTo(access.Expression, x))
			&& IsReferenceTo(argument.Expression, memberName);
	}

	/// <summary>
	/// Tells whether an assignment gives its target a value: a plain one or <c>??=</c>.
	/// </summary>
	private static bool IsAssignment(AssignmentExpressionSyntax assignment)
	{
		return assignment.IsKind(SyntaxKind.SimpleAssignmentExpression)
			|| assignment.IsKind(SyntaxKind.CoalesceAssignmentExpression);
	}

	/// <summary>
	/// Tells whether a value is created where it is assigned: a new object, a collection, the result of a call, or a local
	/// that starts with one.
	/// </summary>
	private static bool IsCreated(ExpressionSyntax value)
	{
		return Unwrap(value) switch
		{
			BaseObjectCreationExpressionSyntax or CollectionExpressionSyntax or InvocationExpressionSyntax => true,
			AwaitExpressionSyntax x => IsCreated(x.Expression),
			ConditionalExpressionSyntax x => IsCreated(x.WhenTrue) || IsCreated(x.WhenFalse),
			BinaryExpressionSyntax x when x.IsKind(SyntaxKind.CoalesceExpression) => IsCreated(x.Left) || IsCreated(x.Right),
			SwitchExpressionSyntax x => x.Arms.Any(static arm => IsCreated(arm.Expression)),
			IdentifierNameSyntax x => FindLocalValue(x) is { } local && IsCreated(local),
			_ => false
		};
	}

	/// <summary>
	/// Tells whether a value is handed to a disposable as it is assigned: it ends with <c>DisposeWith</c>.
	/// </summary>
	private static bool IsHandedToDisposable(ExpressionSyntax value)
	{
		return Unwrap(value) is InvocationExpressionSyntax
		{
			Expression: MemberAccessExpressionSyntax { Name.Identifier.Text: "DisposeWith" }
		};
	}

	/// <summary>
	/// Tells whether a call is a method of <c>Interlocked</c> whose first argument is a member passed by reference.
	/// </summary>
	private static bool IsInterlocked(
		InvocationExpressionSyntax invocation,
		string methodName,
		string memberName)
	{
		return invocation is
		{
			Expression: MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.Text: "Interlocked" } } access,
			ArgumentList.Arguments: [{ } first, ..]
		}
			&& access.Name.Identifier.Text == methodName
			&& first.RefKindKeyword.IsKind(SyntaxKind.RefKeyword)
			&& IsReferenceTo(first.Expression, memberName);
	}

	/// <summary>
	/// Tells whether an expression names a member of the type: by its name alone or after <c>this</c>.
	/// </summary>
	private static bool IsReferenceTo(ExpressionSyntax expression, string name)
	{
		return Unwrap(expression) switch
		{
			IdentifierNameSyntax x => x.Identifier.Text == name,
			MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } x => x.Name.Identifier.Text == name,
			_ => false
		};
	}

	/// <summary>
	/// Tells whether a node releases what a name holds: a dispose call, plain or conditional, a <c>using</c>,
	/// <c>Interlocked.Exchange</c>, or an empty value given to a serial disposable.
	/// </summary>
	private static bool IsRelease(
		SyntaxNode node,
		string name,
		Type memberType)
	{
		return node switch
		{
			InvocationExpressionSyntax x => IsReleaseCall(x, name, memberType) || IsInterlocked(x, "Exchange", name),
			ConditionalAccessExpressionSyntax
			{
				WhenNotNull: InvocationExpressionSyntax { Expression: MemberBindingExpressionSyntax binding }
			} x => IsReferenceTo(x.Expression, name) && IsReleaseMethod(binding.Name.Identifier.Text, memberType),
			UsingStatementSyntax { Expression: { } expression } => IsReferenceTo(expression, name),
			LocalDeclarationStatementSyntax x when x.UsingKeyword.IsKind(SyntaxKind.UsingKeyword) => x
				.Declaration
				.Variables
				.Any(y => y.Initializer is { } initializer && IsReferenceTo(initializer.Value, name)),
			AssignmentExpressionSyntax
			{
				Left: MemberAccessExpressionSyntax { Name.Identifier.Text: "Disposable" } access,
				Right: LiteralExpressionSyntax value
			} => value.IsKind(SyntaxKind.NullLiteralExpression)
				&& typeof(SerialDisposable).IsAssignableFrom(memberType)
				&& IsReferenceTo(access.Expression, name),
			_ => false
		};
	}

	/// <summary>
	/// Tells whether a call releases the object it is made on: a method that disposes it or hands it on.
	/// </summary>
	private static bool IsReleaseCall(
		InvocationExpressionSyntax invocation,
		string name,
		Type memberType)
	{
		return invocation.Expression is MemberAccessExpressionSyntax access
			&& IsReferenceTo(access.Expression, name)
			&& IsReleaseMethod(access.Name.Identifier.Text, memberType);
	}

	/// <summary>
	/// Tells whether a node takes a member into a local that the member around the node then releases: a local that starts
	/// with the member, or a variable of a pattern that tests it.
	/// </summary>
	private static bool IsReleasedThroughAlias(
		SyntaxNode node,
		string memberName,
		Type memberType)
	{
		IEnumerable<string> aliases = node switch
		{
			VariableDeclaratorSyntax { Parent.Parent: LocalDeclarationStatementSyntax, Initializer: { } initializer } x
				when IsReferenceTo(initializer.Value, memberName) => [x.Identifier.Text],
			IsPatternExpressionSyntax x when IsReferenceTo(x.Expression, memberName) => x
				.Pattern
				.DescendantNodesAndSelf()
				.OfType<SingleVariableDesignationSyntax>()
				.Select(static y => y.Identifier.Text),
			_ => []
		};

		MemberDeclarationSyntax? member = node.FirstAncestorOrSelf<MemberDeclarationSyntax>();

		return member is not null
			&& aliases.Any(alias => member.DescendantNodes().Any(x => IsRelease(x, alias, memberType)));
	}

	/// <summary>
	/// Tells whether a method releases the object it is called on: a dispose method, <c>DisposeWith</c>, or
	/// <c>Clear</c> of a composite disposable, which disposes what it holds.
	/// </summary>
	private static bool IsReleaseMethod(string methodName, Type memberType)
	{
		return ReleaseMethods.Contains(methodName)
			|| (methodName == nameof(CompositeDisposable.Clear) && typeof(CompositeDisposable).IsAssignableFrom(memberType));
	}

	/// <summary>
	/// Removes the parentheses, the casts and the <c>!</c> around an expression.
	/// </summary>
	private static ExpressionSyntax Unwrap(ExpressionSyntax expression)
	{
		return expression switch
		{
			ParenthesizedExpressionSyntax x => Unwrap(x.Expression),
			CastExpressionSyntax x => Unwrap(x.Expression),
			PostfixUnaryExpressionSyntax x when x.IsKind(SyntaxKind.SuppressNullableWarningExpression) => Unwrap(x.Operand),
			_ => expression
		};
	}
	#endregion
}
