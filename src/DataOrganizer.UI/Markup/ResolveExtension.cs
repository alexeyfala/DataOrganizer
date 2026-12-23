using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using System;

namespace DataOrganizer.UI.Markup;

/// <summary>
/// XAML markup extension that resolves an instance of <see cref="Type" /> where constructor injection is not available.
/// </summary>
internal sealed class ResolveExtension : MarkupExtension
{
	#region Properties
	/// <summary>
	/// Key of a service registered under one; <c>null</c> for a service registered without a key.
	/// </summary>
	public object? Key { get; init; }

	/// <summary>
	/// Type to resolve, given positionally through the constructor (<c>{markup:Resolve {x:Type …}}</c>) or by name
	/// (<c>{markup:Resolve Type={x:Type …}}</c>).
	/// </summary>
	public Type? Type { get; init; }
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="ResolveExtension" /> class.
	/// </summary>
	public ResolveExtension()
	{
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="ResolveExtension" /> class.
	/// </summary>
	public ResolveExtension(Type type) => Type = type;
	#endregion

	#region Methods
	/// <inheritdoc />
	public override object ProvideValue(IServiceProvider serviceProvider)
	{
		if (Type is null)
		{
			throw new InvalidOperationException($"{nameof(ResolveExtension)}.{nameof(Type)} must be specified.");
		}

		// App.Services is null when the type tree is materialized outside of a running application (e.g., in headless
		// unit tests); returning null leaves DataContext unset on the target.
		if (App.Services is not { } services)
		{
			return null!;
		}

		return Key is null
			? services.GetRequiredService(Type)
			: services.GetRequiredKeyedService(Type, Key);
	}
	#endregion
}
