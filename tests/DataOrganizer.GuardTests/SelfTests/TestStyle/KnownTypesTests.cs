using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.TestStyle;

namespace DataOrganizer.GuardTests.SelfTests.TestStyle;

/// <summary>
/// Tests of <see cref="KnownTypes" /> type.
/// </summary>
[TestFixture]
internal sealed class KnownTypesTests
{
	#region Methods
	/// <summary>
	/// <see cref="KnownTypes.IsInterfaceName" />: the name of an interface starts with <c>I</c> and a capital letter;
	/// a class whose name only starts with <c>I</c> is none.
	/// </summary>
	[TestCase("IDisposable", true)]
	[TestCase("IRecipient<Message>", true)]
	[TestCase("IlCallReader", false)]
	[TestCase("OSPlatform", false)]
	[TestCase("I", false)]
	public void IsInterfaceName_Takes_I_Before_A_Capital_Letter(string name, bool expected)
	{
		// Act
		bool result = KnownTypes.IsInterfaceName(name);

		// Assert
		result
			.Should()
			.Be(expected);
	}
	#endregion
}
