using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.InternetBs.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Application;

/// <summary>The operation about the account itself: whether the host can reach Internet.bs with the saved
/// credentials.</summary>
internal sealed class InternetBsAccountOperations
{
    /// <summary>The calls to Internet.bs.</summary>
    private readonly IInternetBsApi _api;

    /// <summary>Where a failed test is recorded, by exception type only.</summary>
    private readonly ILogger _logger;

    /// <summary>Initializes a new instance of the <see cref="InternetBsAccountOperations"/> class.</summary>
    /// <param name="api">The calls to Internet.bs.</param>
    /// <param name="logger">Where a failed test is recorded.</param>
    public InternetBsAccountOperations(IInternetBsApi api, ILogger logger)
    {
        _api = api;
        _logger = logger;
    }

    /// <summary>
    /// Tests the connection by reading the balance of the account, which changes nothing. An Internet.bs that cannot be
    /// reached is the answer this operation exists to give, so it is an outcome here and not an exception; a cancelled
    /// call still throws.
    /// </summary>
    /// <param name="context">The account to test.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// Connected when Internet.bs accepts the credentials, not configured when they are missing or the test mode and
    /// the address disagree, authentication failed when Internet.bs refuses them, otherwise unreachable. No version or
    /// count is made up.
    /// </returns>
    public async Task<PanelConnectionTestResult> TestConnectionAsync(
        RegistrarTestConnectionContext context,
        CancellationToken ct)
    {
        if (InternetBsConnection.TryCreate(context.Connection) is not { } connection)
        {
            return PanelConnectionTestResult.Failed(PanelConnectionOutcome.NotConfigured);
        }

        try
        {
            var reply = await _api.ProbeAsync(connection, ct);
            return reply.Failure switch
            {
                null => PanelConnectionTestResult.Connected(null, null),
                InternetBsFailure.AccessDenied => PanelConnectionTestResult.Failed(
                    PanelConnectionOutcome.AuthenticationFailed),
                _ => PanelConnectionTestResult.Failed(PanelConnectionOutcome.Unreachable),
            };
        }
        catch (Exception exception) when (exception is InternetBsUnavailableException
            or InternetBsUnexpectedReplyException)
        {
            // Only the type is logged: it already says what went wrong, and nothing else may reach the log line.
            _logger.LogWarning(
                "The Internet.bs connection test failed with {ExceptionType}.",
                exception.GetType().Name);
            return PanelConnectionTestResult.Failed(PanelConnectionOutcome.Unreachable);
        }
    }
}
