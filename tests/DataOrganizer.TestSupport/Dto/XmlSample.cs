using System.Xml.Serialization;

namespace DataOrganizer.TestSupport.Dto;

/// <summary>
/// Sample DTO for serialization round-trip tests. Must be a public top-level type so
/// <see cref="XmlSerializer" /> can reflect on it.
/// </summary>
public sealed class XmlSample
{
	#region Properties
	/// <summary>
	/// Name kept in the sample.
	/// </summary>
	public string Name { get; set; } = string.Empty;

	/// <summary>
	/// Number kept in the sample.
	/// </summary>
	public int Number { get; set; }
	#endregion
}
