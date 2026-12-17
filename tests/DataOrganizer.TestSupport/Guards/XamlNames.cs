using System.Xml.Linq;

namespace DataOrganizer.TestSupport.Guards;

/// <summary>
/// Names of the XAML language in markup, the attributes with the <c>x:</c> prefix.
/// </summary>
public static class XamlNames
{
	#region Data
	/// <summary>
	/// <c>x:Class</c>, the type a markup file builds.
	/// </summary>
	public static readonly XName Class = XNamespace.Get(LanguageNamespace) + "Class";

	/// <summary>
	/// <c>x:Key</c>, the key that declares a resource.
	/// </summary>
	public static readonly XName Key = XNamespace.Get(LanguageNamespace) + "Key";

	/// <summary>
	/// Namespace of the XAML language.
	/// </summary>
	private const string LanguageNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";
	#endregion
}
