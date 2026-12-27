using AwesomeAssertions;
using DataOrganizer.TestSupport.Guards.Attributes;
using System;
using System.Linq;

namespace DataOrganizer.GuardTests.Guards.TestStyle;

/// <summary>
/// Guards the guards of this project against losing <see cref="GuardAttribute" />, by which a test run leaves them out
/// and the report of the guards finds them.
/// </summary>
[Guard]
[TestFixture]
internal sealed class GuardMarkTests
{
	#region Data
	/// <summary>
	/// Start of the namespaces of the guards, one for each topic.
	/// </summary>
	private const string GuardsNamespacePrefix = "DataOrganizer.GuardTests.Guards.";
	#endregion

	#region Methods
	/// <summary>
	/// Every class of the guards carries the attribute.
	/// </summary>
	[Test]
	public void Guards_Carry_The_Attribute()
	{
		// Act
		Type[] guards =
		[
			.. typeof(GuardMarkTests)
				.Assembly
				.GetTypes()
				.Where(static x => !x.IsNested && x.Namespace?.StartsWith(GuardsNamespacePrefix, StringComparison.Ordinal) is true)
		];

		string[] unmarked =
		[
			.. guards
				.Where(static x => !x.IsDefined(typeof(GuardAttribute), inherit: false))
				.Select(static x => x.FullName!)
		];

		// Assert
		guards
			.Should()
			.NotBeEmpty();

		unmarked
			.Should()
			.HaveCount(0);
	}
	#endregion
}
