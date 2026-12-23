using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Reads the names that the target of a write writes.
/// </summary>
internal static class WriteTargetReader
{
	#region Methods
	/// <summary>
	/// Enumerates the names a target of a write writes: the name of a member or of a local, or each name of a tuple.
	/// </summary>
	public static IEnumerable<SimpleNameSyntax> EnumerateNames(ExpressionSyntax target)
	{
		return target switch
		{
			SimpleNameSyntax name => [name],
			MemberAccessExpressionSyntax access => [access.Name],
			MemberBindingExpressionSyntax binding => [binding.Name],
			TupleExpressionSyntax tuple => tuple.Arguments.SelectMany(static x => EnumerateNames(x.Expression)),
			_ => []
		};
	}

	/// <summary>
	/// Enumerates the names an assignment writes; a member that an initializer fills in place is read, not written.
	/// </summary>
	public static IEnumerable<SimpleNameSyntax> EnumerateWritten(AssignmentExpressionSyntax assignment)
	{
		return assignment.Right is InitializerExpressionSyntax ? [] : EnumerateNames(assignment.Left);
	}

	/// <summary>
	/// Tells whether a plain assignment writes a name, its target or a member an initializer sets; a compound assignment
	/// also reads its target.
	/// </summary>
	public static bool IsAssigned(SimpleNameSyntax name)
	{
		return name
			.Ancestors()
			.OfType<AssignmentExpressionSyntax>()
			.Any(x => x.IsKind(SyntaxKind.SimpleAssignmentExpression) && EnumerateWritten(x).Contains(name));
	}
	#endregion
}
