using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Soenneker.Lucide.Runners.Icons.Utils.Abstract;

namespace Soenneker.Lucide.Runners.Icons;

/// <summary>
/// Represents the console hosted service.
/// </summary>
public sealed class ConsoleHostedService : IHostedService
{
    private readonly ILogger<ConsoleHostedService> _logger;

    private readonly IHostApplicationLifetime _appLifetime;
    private readonly IFileOperationsUtil _fileOperationsUtil;

    private int? _exitCode;

    public ConsoleHostedService(ILogger<ConsoleHostedService> logger, IHostApplicationLifetime appLifetime,
        IFileOperationsUtil fileOperationsUtil)
    {
        _logger = logger;
        _appLifetime = appLifetime;
        _fileOperationsUtil = fileOperationsUtil;
    }

    /// <summary>
    /// Starts the console hosted service and begins its background work.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task that completes after the console hosted service has started.</returns>
    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        _appLifetime.ApplicationStarted.Register(static state =>
        {
            var (service, token) = ((ConsoleHostedService, CancellationToken))state!;
            _ = service.RunAsync(token);
        }, (this, cancellationToken));

        return Task.CompletedTask;
    }

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        // Yield off the host's startup callback without wrapping the asynchronous work in Task.Run.
        await Task.CompletedTask.ConfigureAwait(ConfigureAwaitOptions.ForceYielding);

        _logger.LogInformation("Running console hosted service ...");

        try
        {
            await _fileOperationsUtil.Process(cancellationToken);

            _logger.LogInformation("Complete!");

            _exitCode = 0;
        }
        catch (Exception e)
        {
            if (Debugger.IsAttached)
                Debugger.Break();

            _logger.LogError(e, "Unhandled exception");

            _exitCode = 1;
        }
        finally
        {
            // Stop the application once the work is done
            _appLifetime.StopApplication();
        }
    }

    /// <summary>
    /// Stops the console hosted service and waits for its background work to finish.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task that completes after the console hosted service has stopped.</returns>
    public Task StopAsync(CancellationToken cancellationToken)
    {
        if (_logger.IsEnabled(LogLevel.Debug))
            _logger.LogDebug("Exiting with return code: {exitCode}", _exitCode);

        // Exit code may be null if the user cancelled via Ctrl+C/SIGTERM
        Environment.ExitCode = _exitCode.GetValueOrDefault(-1);
        return Task.CompletedTask;
    }
}
