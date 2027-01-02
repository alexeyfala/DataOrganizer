using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using DataOrganizer.Security.Enums;
using DataOrganizer.UI.Behaviors.Security;
using DataOrganizer.UI.UnitTests.TestHelpers;

namespace DataOrganizer.UI.UnitTests.Behaviors.Security;

/// <summary>
/// Tests of <see cref="PasswordValidityBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class PasswordValidityBehaviorTests
{
	#region Data
	/// <summary>
	/// Minimum length the tested behavior is set up with.
	/// </summary>
	private const int MinimumLength = 8;
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="PasswordValidityBehavior.IsPasswordAccepted" />: an empty confirmation is not yet
	/// a mismatch, and the password alone already counts as accepted.
	/// </summary>
	[AvaloniaTest]
	public void Create_Accepts_The_Password_While_The_Confirmation_Is_Empty()
	{
		// Arrange
		Setup setup = CreateSetup(isConfirmationRequired: true);

		// Act
		setup.Password.Text = new('a', MinimumLength);

		// Assert
		setup.Sut.IsPasswordAccepted
			.Should()
			.BeTrue();

		setup.Sut.IsConfirmationMismatched
			.Should()
			.BeFalse();

		setup.Sut.IsValid
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="PasswordValidityBehavior.Strength" />: the password being set is rated as it is typed.
	/// </summary>
	[AvaloniaTest]
	[TestCase("password", PasswordStrength.Weak)]
	[TestCase("aB3#kL9", PasswordStrength.Fair)]
	[TestCase("aB3#kL9%mZ", PasswordStrength.Strong)]
	[TestCase("aB3#kL9%mZ2^qT", PasswordStrength.VeryStrong)]
	public void Create_Rates_The_Password(string typed, PasswordStrength expected)
	{
		// Arrange
		Setup setup = CreateSetup(isConfirmationRequired: true);

		// Act
		setup.Password.Text = typed;

		// Assert
		setup.Sut.Strength
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="PasswordValidityBehavior.IsConfirmationMismatched" />: a confirmation that differs
	/// from the password is reported and blocks the result.
	/// </summary>
	[AvaloniaTest]
	public void Create_Refuses_A_Differing_Confirmation()
	{
		// Arrange
		Setup setup = CreateSetup(isConfirmationRequired: true);

		// Act
		setup.Password.Text = new('a', MinimumLength);

		setup.Confirmation.Text = new('b', MinimumLength);

		// Assert
		setup.Sut.IsConfirmationMismatched
			.Should()
			.BeTrue();

		setup.Sut.IsValid
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="PasswordValidityBehavior.IsValid" />: a password shorter than the minimum
	/// is refused while a new one is being set.
	/// </summary>
	[AvaloniaTest]
	public void Create_Refuses_A_Password_Below_The_Minimum_Length()
	{
		// Arrange
		Setup setup = CreateSetup(isConfirmationRequired: true);

		// Act
		setup.Password.Text = new('a', MinimumLength - 1);

		setup.Confirmation.Text = setup.Password.Text;

		// Assert
		setup.Sut.IsPasswordTooShort
			.Should()
			.BeTrue();

		setup.Sut.IsPasswordAccepted
			.Should()
			.BeFalse();

		setup.Sut.IsValid
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="PasswordValidityBehavior.IsValid" />: a password of exactly the minimum length
	/// repeated in the confirmation passes.
	/// </summary>
	[AvaloniaTest]
	public void Create_Takes_A_Password_Of_The_Minimum_Length()
	{
		// Arrange
		Setup setup = CreateSetup(isConfirmationRequired: true);

		// Act
		setup.Password.Text = new('a', MinimumLength);

		setup.Confirmation.Text = setup.Password.Text;

		// Assert
		setup.Sut.IsPasswordTooShort
			.Should()
			.BeFalse();

		setup.Sut.IsConfirmationMismatched
			.Should()
			.BeFalse();

		setup.Sut.IsValid
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="PasswordValidityBehavior.IsValid" />: a password framed by spaces is refused.
	/// </summary>
	[AvaloniaTest]
	[TestCase(" password")]
	[TestCase("password ")]
	public void Edge_Spaces_Are_Refused(string typed)
	{
		// Arrange
		Setup setup = CreateSetup(isConfirmationRequired: false);

		// Act
		setup.Password.Text = typed;

		// Assert
		setup.Sut.IsValid
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="PasswordValidityBehavior.IsConfirmationMismatched" />: a confirmation typed after the inputs have left the
	/// tree and come back is compared with the password.
	/// </summary>
	[AvaloniaTest]
	public void IsConfirmationMismatched_Follows_The_Confirmation_After_The_Inputs_Come_Back()
	{
		// Arrange
		Setup setup = CreateSetup(isConfirmationRequired: true);

		setup.Password.Text = new('a', MinimumLength);

		StackPanel panel = new()
		{
			Children =
			{
				setup.Password,
				setup.Confirmation
			}
		};

		Window window = HeadlessWindow.Show(panel);

		window.Content = null;

		Dispatcher
			.UIThread
			.RunJobs();

		window.Content = panel;

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		setup.Confirmation.Text = new('b', MinimumLength);

		// Assert
		setup.Sut.IsConfirmationMismatched
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="PasswordValidityBehavior.IsPasswordAccepted" />: a password typed after the inputs have left the tree and
	/// come back is checked.
	/// </summary>
	[AvaloniaTest]
	public void IsPasswordAccepted_Follows_The_Password_After_The_Inputs_Come_Back()
	{
		// Arrange
		Setup setup = CreateSetup(isConfirmationRequired: true);

		StackPanel panel = new()
		{
			Children =
			{
				setup.Password,
				setup.Confirmation
			}
		};

		Window window = HeadlessWindow.Show(panel);

		window.Content = null;

		Dispatcher
			.UIThread
			.RunJobs();

		window.Content = panel;

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		setup.Password.Text = new('a', MinimumLength);

		// Assert
		setup.Sut.IsPasswordAccepted
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="PasswordValidityBehavior.IsValid" />: a confirmation that changes while the inputs are out of the tree
	/// leaves the outcome alone.
	/// </summary>
	[AvaloniaTest]
	public void IsValid_Stays_While_The_Inputs_Are_Out_Of_The_Tree()
	{
		// Arrange
		Setup setup = CreateSetup(isConfirmationRequired: true);

		setup.Password.Text = new('a', MinimumLength);

		setup.Confirmation.Text = setup.Password.Text;

		StackPanel panel = new()
		{
			Children =
			{
				setup.Password,
				setup.Confirmation
			}
		};

		Window window = HeadlessWindow.Show(panel);

		window.Content = null;

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		setup.Confirmation.Text = null;

		// Assert
		setup.Sut.IsValid
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="PasswordValidityBehavior.Strength" />: an existing password is not rated, as its
	/// rating changes nothing.
	/// </summary>
	[AvaloniaTest]
	public void Verify_Does_Not_Rate_The_Password()
	{
		// Arrange
		Setup setup = CreateSetup(isConfirmationRequired: false);

		// Act
		setup.Password.Text = "aB3#kL9%mZ2^qT";

		// Assert
		setup.Sut.Strength
			.Should()
			.Be(PasswordStrength.None);
	}

	/// <summary>
	/// <see cref="PasswordValidityBehavior.IsValid" />: the minimum length is not applied while an
	/// existing password is entered, so short ones still open their data.
	/// </summary>
	[AvaloniaTest]
	public void Verify_Ignores_The_Minimum_Length()
	{
		// Arrange
		Setup setup = CreateSetup(isConfirmationRequired: false);

		// Act
		setup.Password.Text = "a";

		// Assert
		setup.Sut.IsPasswordTooShort
			.Should()
			.BeFalse();

		setup.Sut.IsValid
			.Should()
			.BeTrue();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Builds the behavior attached to a password input and bound to a confirmation input.
	/// </summary>
	private static Setup CreateSetup(bool isConfirmationRequired)
	{
		TextBox password = new();

		TextBox confirmation = new();

		PasswordValidityBehavior sut = new()
		{
			ConfirmationInput = confirmation,
			IsConfirmationRequired = isConfirmationRequired,
			MinimumLength = MinimumLength
		};

		Interaction
			.GetBehaviors(password)
			.Add(sut);

		return new()
		{
			Confirmation = confirmation,
			Password = password,
			Sut = sut
		};
	}
	#endregion

	#region Nested Types
	/// <summary>
	/// The behavior attached to a password input and bound to a confirmation input.
	/// </summary>
	private sealed record Setup
	{
		#region Properties
		/// <summary>
		/// Input of the confirmation.
		/// </summary>
		public required TextBox Confirmation { get; init; }

		/// <summary>
		/// Input of the password, which carries the behavior.
		/// </summary>
		public required TextBox Password { get; init; }

		/// <summary>
		/// Behavior under test.
		/// </summary>
		public required PasswordValidityBehavior Sut { get; init; }
		#endregion
	}
	#endregion
}
