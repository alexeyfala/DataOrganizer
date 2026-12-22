using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Reads the calls on a messenger of the MVVM toolkit; the tokens of its channels are not read.
/// </summary>
internal static class MessengerCallReader
{
	#region Data
	/// <summary>
	/// Name of the type parameter of the messenger methods that stands for the message.
	/// </summary>
	private const string MessageParameterName = "TMessage";

	/// <summary>
	/// Name of the first parameter of the messenger methods that take a recipient.
	/// </summary>
	private const string RecipientParameterName = "recipient";
	#endregion

	#region Methods
	/// <summary>
	/// Finds the calls that register a recipient in the files under the path, every file by default.
	/// </summary>
	public static IEnumerable<MessengerCall> FindRegistrations(Compilation compilation, string pathPrefix = "")
	{
		return FindCalls(
			compilation,
			pathPrefix,
			[nameof(IMessenger.Register), nameof(IMessengerExtensions.RegisterAll)]);
	}

	/// <summary>
	/// Finds the calls that send a message in the files under the path, every file by default.
	/// </summary>
	public static IEnumerable<MessengerCall> FindSends(Compilation compilation, string pathPrefix = "")
	{
		return FindCalls(
			compilation,
			pathPrefix,
			[nameof(IMessenger.Send)]);
	}

	/// <summary>
	/// Finds the calls that unregister a recipient in the files under the path, every file by default.
	/// </summary>
	public static IEnumerable<MessengerCall> FindUnregistrations(Compilation compilation, string pathPrefix = "")
	{
		return FindCalls(
			compilation,
			pathPrefix,
			[nameof(IMessenger.Unregister), nameof(IMessenger.UnregisterAll)]);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Enumerates the calls of the messenger methods of the given names in the tree of a semantic model.
	/// </summary>
	private static IEnumerable<MessengerCall> EnumerateCalls(SemanticModel model, IReadOnlyCollection<string> names)
	{
		foreach (InvocationExpressionSyntax call in model
			.SyntaxTree
			.GetRoot()
			.DescendantNodes()
			.OfType<InvocationExpressionSyntax>())
		{
			if (model.GetSymbolInfo(call).Symbol is IMethodSymbol method
				&& names.Contains(method.Name)
				&& method.ContainingNamespace.ToDisplayString() == typeof(IMessenger).Namespace)
			{
				yield return new()
				{
					Location = call.GetLocation(),
					Message = FindMessage(method),
					Recipient = FindRecipient(model, call, method)
				};
			}
		}
	}

	/// <summary>
	/// Finds the calls of the messenger methods of the given names in the files under the path.
	/// </summary>
	private static IEnumerable<MessengerCall> FindCalls(
		Compilation compilation,
		string pathPrefix,
		IReadOnlyCollection<string> names)
	{
		return compilation
			.SyntaxTrees
			.Where(x => x.FilePath.StartsWith(pathPrefix, StringComparison.Ordinal))
			.SelectMany(tree => EnumerateCalls(compilation.GetSemanticModel(tree), names));
	}

	/// <summary>
	/// Finds the type of the message a method is called for; <see langword="null" /> when the method names none.
	/// </summary>
	private static ITypeSymbol? FindMessage(IMethodSymbol method)
	{
		return method.TypeParameters.FirstOrDefault(static x => x.Name == MessageParameterName) is { } parameter
			? method.TypeArguments[parameter.Ordinal]
			: null;
	}

	/// <summary>
	/// Finds the type of the recipient a call gives; <see langword="null" /> when the method takes none.
	/// </summary>
	private static ITypeSymbol? FindRecipient(
		SemanticModel model,
		InvocationExpressionSyntax call,
		IMethodSymbol method)
	{
		return method.Parameters is [{ Name: RecipientParameterName }, ..]
			? model.GetTypeInfo(call.ArgumentList.Arguments[0].Expression).Type
			: null;
	}
	#endregion
}
