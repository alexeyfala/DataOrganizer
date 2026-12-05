using AwesomeAssertions;
using DataOrganizer.Security.Helpers;
using DataOrganizer.TestSupport.Common;

namespace DataOrganizer.Security.UnitTests.Helpers;

/// <summary>
/// Tests of <see cref="SecretMask" /> type.
/// </summary>
[TestFixture]
internal sealed class SecretMaskTests
{
	#region Methods
	/// <summary>
	/// <see cref="SecretMask.Apply" />: a hidden value shows the same mask whatever its length.
	/// </summary>
	[Test]
	public void Apply_Hides_The_Length_Of_A_Hidden_Value()
	{
		// Act
		string? result = SecretMask.Apply(RandomString.Create(40), isHidden: true);

		// Assert
		result
			.Should()
			.Be(SecretMask.Apply("a", isHidden: true))
			.And
			.NotBeNullOrEmpty();
	}

	/// <summary>
	/// <see cref="SecretMask.Apply" />: an empty value shows no mask.
	/// </summary>
	[TestCase(null)]
	[TestCase("")]
	public void Apply_Shows_No_Mask_For_An_Empty_Value(string? value)
	{
		// Act
		string? result = SecretMask.Apply(value, isHidden: true);

		// Assert
		result
			.Should()
			.Be(value);
	}

	/// <summary>
	/// <see cref="SecretMask.Apply" />: a value that is not hidden is shown as it is.
	/// </summary>
	[Test]
	public void Apply_Shows_The_Value_That_Is_Not_Hidden()
	{
		// Arrange
		string value = RandomString.Create(16);

		// Act
		string? result = SecretMask.Apply(value, isHidden: false);

		// Assert
		result
			.Should()
			.Be(value);
	}

	/// <summary>
	/// <see cref="SecretMask.Replace" />: a text without the mask stays as it is.
	/// </summary>
	[Test]
	public void Replace_Leaves_A_Text_Without_The_Mask([Values(null, "", "plain text")] string? text)
	{
		// Act
		string? result = SecretMask.Replace(text, RandomString.Create(10));

		// Assert
		result
			.Should()
			.Be(text);
	}

	/// <summary>
	/// <see cref="SecretMask.Replace" />: the mask inside a text gives way to the replacement, and the rest of the text
	/// stays.
	/// </summary>
	[Test]
	public void Replace_Puts_The_Replacement_In_Place_Of_The_Mask()
	{
		// Arrange
		string mask = SecretMask.Apply(RandomString.Create(10), isHidden: true)!;

		string replacement = RandomString.Create(10);

		// Act
		string? result = SecretMask.Replace($"Delete «{mask}»?", replacement);

		// Assert
		result
			.Should()
			.Be($"Delete «{replacement}»?");
	}
	#endregion
}
