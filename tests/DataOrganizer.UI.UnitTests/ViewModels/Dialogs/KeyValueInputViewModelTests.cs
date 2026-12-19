using Autofac.Extras.Moq;
using AwesomeAssertions;
using DataOrganizer.TestSupport.Common;
using DataOrganizer.UI.ViewModels.Dialogs;
using System;
using System.Threading.Tasks;

namespace DataOrganizer.UI.UnitTests.ViewModels.Dialogs;

/// <summary>
/// Tests of <see cref="KeyValueInputViewModel" /> type.
/// </summary>
[TestFixture]
internal sealed class KeyValueInputViewModelTests
{
	#region Methods
	/// <summary>
	/// <see cref="KeyValueInputViewModel.CancelCommand" />: executing the command yields a false result.
	/// </summary>
	[Test]
	public async Task CancelCommand_Sets_False_Result()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		KeyValueInputViewModel sut = mock.Create<KeyValueInputViewModel>();

		// Act
		_ = Task.Run(() => sut.CancelCommand.Execute(null));

		bool result = await sut.GetResultAsync(new TaskCompletionSource().Task);

		// Assert
		result
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="KeyValueInputViewModel.ConfirmCommand" />: a key that its check rejects cannot be confirmed, the second way
	/// neither.
	/// </summary>
	[Test]
	public void ConfirmCommand_Cannot_Execute_With_A_Rejected_Key()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		KeyValueInputViewModel sut = mock.Create<KeyValueInputViewModel>();

		// Act
		sut.Initialize(new()
		{
			DefaultButtonText = RandomString.Create(10),
			Header = RandomString.Create(10),
			Key = "taken",
			KeyValidator = static _ => "Taken"
		});

		// Assert
		sut.ConfirmCommand.CanExecute(null)
			.Should()
			.BeFalse();

		sut.ConfirmSecondaryCommand.CanExecute(null)
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="KeyValueInputViewModel.ConfirmCommand" />: executing the command with a key set yields a true result.
	/// </summary>
	[Test]
	public async Task ConfirmCommand_Sets_True_Result_When_Key_Is_Provided()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		KeyValueInputViewModel sut = mock.Create<KeyValueInputViewModel>();

		sut.Key = "some-key";

		// Act
		_ = Task.Run(() => sut.ConfirmCommand.Execute(null));

		bool result = await sut.GetResultAsync(new TaskCompletionSource().Task);

		// Assert
		result
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="KeyValueInputViewModel.ConfirmSecondaryCommand" />: without a key the input cannot be confirmed the second
	/// way either.
	/// </summary>
	[Test]
	public void ConfirmSecondaryCommand_Cannot_Execute_Without_A_Key()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		KeyValueInputViewModel sut = mock.Create<KeyValueInputViewModel>();

		// Act
		sut.Key = "   ";

		// Assert
		sut.ConfirmSecondaryCommand
			.CanExecute(null)
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="KeyValueInputViewModel.ConfirmSecondaryCommand" />: executing the command with a key set yields a true
	/// result, confirmed the second way, which <see cref="KeyValueInputViewModel.ConfirmCommand" /> leaves unset.
	/// </summary>
	[Test]
	public async Task ConfirmSecondaryCommand_Sets_True_Result_Confirmed_The_Second_Way([Values] bool isSecondary)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		KeyValueInputViewModel sut = mock.Create<KeyValueInputViewModel>();

		sut.Key = "some-key";

		// Act
		_ = Task.Run(() => (isSecondary ? sut.ConfirmSecondaryCommand : sut.ConfirmCommand).Execute(null));

		bool result = await sut.GetResultAsync(new TaskCompletionSource().Task);

		// Assert
		result
			.Should()
			.BeTrue();

		sut.IsSecondaryConfirmed
			.Should()
			.Be(isSecondary);
	}

	/// <summary>
	/// <see cref="KeyValueInputViewModel.Initialize" />: the given key is checked by the given check as it is set.
	/// </summary>
	[Test]
	public void Initialize_Checks_The_Given_Key()
	{
		// Arrange
		const string error = "Taken";

		using AutoMock mock = AutoMock.GetLoose();

		KeyValueInputViewModel sut = mock.Create<KeyValueInputViewModel>();

		// Act
		sut.Initialize(new()
		{
			DefaultButtonText = RandomString.Create(10),
			Header = RandomString.Create(10),
			Key = "taken",
			KeyValidator = static key => key == "taken" ? error : null
		});

		// Assert
		sut.KeyError
			.Should()
			.Be(error);
	}

	/// <summary>
	/// <see cref="KeyValueInputViewModel.Initialize" />: all view-model properties are set from the provided data.
	/// </summary>
	[Test]
	public void Initialize_Initializes_Properties()
	{
		// Arrange
		const int length = 10;

		string defaultButtonText = RandomString.Create(length);

		string header = RandomString.Create(length);

		string key = RandomString.Create(length);

		string keyHint = RandomString.Create(length);

		string secondaryConfirmText = RandomString.Create(length);

		string value = RandomString.Create(length);

		string valueHint = RandomString.Create(length);

		using AutoMock mock = AutoMock.GetLoose();

		KeyValueInputViewModel sut = mock.Create<KeyValueInputViewModel>();

		// Act
		sut.Initialize(new()
		{
			DefaultButtonText = defaultButtonText,
			Header = header,
			Key = key,
			KeyHint = keyHint,
			SecondaryConfirmText = secondaryConfirmText,
			Value = value,
			ValueHint = valueHint
		});

		// Assert
		sut.DefaultButtonText
			.Should()
			.Be(defaultButtonText);

		sut.Header
			.Should()
			.Be(header);

		sut.Key
			.Should()
			.Be(key);

		sut.KeyHint
			.Should()
			.Be(keyHint);

		sut.SecondaryConfirmText
			.Should()
			.Be(secondaryConfirmText);

		sut.Value
			.Should()
			.Be(value);

		sut.ValueHint
			.Should()
			.Be(valueHint);

		sut.IsValueInputVisible
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="KeyValueInputViewModel.Initialize" />: maps the key-input mask flag from the parameters.
	/// </summary>
	[Test]
	public void Initialize_Sets_IsKeyMasked([Values] bool maskKeyInput)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		KeyValueInputViewModel sut = mock.Create<KeyValueInputViewModel>();

		// Act
		sut.Initialize(new()
		{
			DefaultButtonText = RandomString.Create(10),
			Header = RandomString.Create(10),
			MaskKeyInput = maskKeyInput
		});

		// Assert
		sut.IsKeyMasked
			.Should()
			.Be(maskKeyInput);
	}

	/// <summary>
	/// <see cref="KeyValueInputViewModel.Initialize" />: maps the sensitivity of the edited text from the parameters.
	/// </summary>
	[Test]
	public void Initialize_Sets_IsSensitive([Values] bool isSensitive)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		KeyValueInputViewModel sut = mock.Create<KeyValueInputViewModel>();

		// Act
		sut.Initialize(new()
		{
			DefaultButtonText = RandomString.Create(10),
			Header = RandomString.Create(10),
			IsSensitive = isSensitive
		});

		// Assert
		sut.IsSensitive
			.Should()
			.Be(isSensitive);
	}

	/// <summary>
	/// <see cref="KeyValueInputViewModel.Initialize" />: maps the value-input mask flag from the parameters.
	/// </summary>
	[Test]
	public void Initialize_Sets_IsValueMasked([Values] bool maskValueInput)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		KeyValueInputViewModel sut = mock.Create<KeyValueInputViewModel>();

		// Act
		sut.Initialize(new()
		{
			DefaultButtonText = RandomString.Create(10),
			Header = RandomString.Create(10),
			MaskValueInput = maskValueInput
		});

		// Assert
		sut.IsValueMasked
			.Should()
			.Be(maskValueInput);
	}

	/// <summary>
	/// <see cref="KeyValueInputViewModel.Key" />: each typed key is checked again, so a rejected key keeps an error and an
	/// accepted one clears it.
	/// </summary>
	[TestCase("taken too", ExpectedResult = "Taken")]
	[TestCase("free", ExpectedResult = null)]
	public string? Key_Checks_The_Typed_Key(string key)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		KeyValueInputViewModel sut = mock.Create<KeyValueInputViewModel>();

		sut.Initialize(new()
		{
			DefaultButtonText = RandomString.Create(10),
			Header = RandomString.Create(10),
			Key = "taken",
			KeyValidator = static x => x.StartsWith("taken", StringComparison.Ordinal) ? "Taken" : null
		});

		// Act
		sut.Key = key;

		// Assert
		return sut.KeyError;
	}
	#endregion
}
