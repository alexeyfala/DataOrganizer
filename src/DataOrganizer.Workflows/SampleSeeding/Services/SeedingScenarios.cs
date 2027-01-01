using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Infrastructure.Notifications.Extensions;
using DataOrganizer.Infrastructure.Notifications.Helpers;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Workflows.SampleSeeding.Interfaces;
using Serilog;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Workflows.SampleSeeding.Services;

/// <inheritdoc cref="ISeedingScenarios" />
[ExcludeFromCodeCoverage(Justification = "Sample data for debugging, kept without tests")]
internal sealed class SeedingScenarios : ISeedingScenarios
{
	#region Data
	/// <inheritdoc cref="IClipboardLogSeeder" />
	private readonly IClipboardLogSeeder _clipboardLogSeeder;

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;

	/// <inheritdoc cref="IMessenger" />
	private readonly IMessenger _messenger;

	/// <inheritdoc cref="ISampleSeeder" />
	private readonly ISampleSeeder _sampleSeeder;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="SeedingScenarios" /> class.
	/// </summary>
	public SeedingScenarios(
		IClipboardLogSeeder clipboardLogSeeder,
		ILogger logger,
		IMessenger messenger,
		ISampleSeeder sampleSeeder)
	{
		_clipboardLogSeeder = clipboardLogSeeder;

		_logger = logger;

		_messenger = messenger;

		_sampleSeeder = sampleSeeder;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public Task SeedBrokenSamplesAsync(Collection<ExplorerItemDtoBase> hierarchy)
	{
		return SeedAsync("Seed broken samples", _sampleSeeder.SeedBrokenAsync, hierarchy);
	}

	/// <inheritdoc />
	public async Task SeedClipboardHistoryAsync()
	{
		_logger.LogInformation("Seed clipboard history");

		try
		{
			await _clipboardLogSeeder
				.SeedAsync()
				.ConfigureAwait(false);
		}
		catch (Exception ex)
		{
			_logger.LogException("The sample clipboard entries could not be added.", ex);
		}
	}

	/// <inheritdoc />
	public Task SeedLargeSamplesAsync(Collection<ExplorerItemDtoBase> hierarchy)
	{
		return SeedAsync("Seed large samples", _sampleSeeder.SeedLargeAsync, hierarchy);
	}

	/// <inheritdoc />
	public Task SeedSamplesAsync(Collection<ExplorerItemDtoBase> hierarchy)
	{
		return SeedAsync("Seed samples", _sampleSeeder.SeedAsync, hierarchy);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Adds to the hierarchy the run of samples that <paramref name="seed" /> writes to the database, with the progress bar
	/// on.
	/// </summary>
	private async Task SeedAsync(
		string logMessage,
		Func<CancellationToken, Task<FolderDto>> seed,
		Collection<ExplorerItemDtoBase> hierarchy)
	{
		_logger.LogInformation(logMessage);

		try
		{
			using ProgressScope _ = _messenger.ShowProgress();

			FolderDto run = await seed(CancellationToken.None).ConfigureAwait(true);

			hierarchy.Add(run);
		}
		catch (Exception ex)
		{
			_logger.LogException("The sample objects could not be added.", ex);
		}
	}
	#endregion
}
