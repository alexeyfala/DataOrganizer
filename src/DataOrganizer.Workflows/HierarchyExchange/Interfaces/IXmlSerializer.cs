using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace DataOrganizer.Workflows.HierarchyExchange.Interfaces;

/// <summary>
/// Serializes and deserializes Xml through <see cref="System.Xml.Serialization" />.
/// </summary>
public interface IXmlSerializer
{
	#region Methods
	/// <summary>
	/// Deserializes a document that has already been read into <typeparamref name="T"/>.
	/// </summary>
	T? Deserialize<T>(XDocument document);

	/// <summary>
	/// Asynchronously reads XML content from a stream into a document, with document type
	/// definitions and external resources turned off.
	/// </summary>
	Task<XDocument> LoadDocumentAsync(Stream stream, CancellationToken token = default);

	/// <summary>
	/// Serializes <paramref name="value"/> directly into <paramref name="stream"/>,
	/// avoiding the materialization of an intermediate string in memory.
	/// </summary>
	void Serialize<T>(Stream stream, T value);
	#endregion
}
