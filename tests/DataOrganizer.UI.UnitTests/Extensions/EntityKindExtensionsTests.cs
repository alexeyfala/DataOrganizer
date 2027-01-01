using AwesomeAssertions;
using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.UI.Extensions;
using System;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Extensions;

/// <summary>
/// Tests of <see cref="EntityKindExtensions" /> type.
/// </summary>
[TestFixture]
internal sealed class EntityKindExtensionsTests
{
	#region Methods
	/// <summary>
	/// <see cref="EntityKindExtensions.GetDisplayName" />: every kind has a name of its own.
	/// </summary>
	[Test]
	public void GetDisplayName_Names_Each_Kind_Differently()
	{
		// Act
		string[] names = [.. Enum.GetValues<EntityKind>().Select(static x => x.GetDisplayName())];

		// Assert
		names
			.Should()
			.OnlyHaveUniqueItems();
	}
	#endregion
}
