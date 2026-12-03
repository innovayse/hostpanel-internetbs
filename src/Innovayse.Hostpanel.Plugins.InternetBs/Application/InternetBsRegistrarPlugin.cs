using Hostpanel.Sdk.Base;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Lifecycle;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain;
using Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Application;

/// <summary>
/// The Internet.bs domain registrar plugin: the entry point named in <c>plugin.json</c>. It implements the domain
/// operations of <see cref="IRegistrarOperationsPlugin"/> and the e-mail forwarding of
/// <see cref="IRegistrarEmailForwardingPlugin"/>, and hands each one to the class that owns it. It is the one place
/// that composes the Infrastructure client, since the host builds the plugin from its configuration and the transport
/// it passes in.
/// </summary>
/// <remarks>
/// <para>
/// One plugin serves one Internet.bs account, which arrives in every call as a <see cref="RegistrarConnection"/>; the
/// plugin keeps no state between calls. A refusal, a domain the account does not hold and an operation Internet.bs
/// lacks are outcomes. The plugin throws only when it does not know what happened. The key, the password, the
/// authorization code, the contacts and Internet.bs' own sentences never reach a result, a log line or an exception
/// message.
/// </para>
/// <para>
/// Internet.bs has no WHOIS lookup command (the test environment answers code 107013, "API command does not exist", to
/// <c>Domain/Whois</c>) and no switch that turns its DNS hosting or its e-mail forwarding on or off, so
/// <see cref="IRegistrarWhoisPlugin"/> and <see cref="IRegistrarDnsManagementPlugin"/> are not implemented, and the
/// forwarding switch is <c>NotSupported</c>.
/// </para>
/// </remarks>
public sealed class InternetBsRegistrarPlugin : RegistrarProviderBase,
    IRegistrarOperationsPlugin,
    IRegistrarEmailForwardingPlugin,
    IPluginStatus
{
    /// <summary>The plugin id as declared in plugin.json.</summary>
    public const string PluginId = "internetbs";

    /// <summary>The operations that sell a domain.</summary>
    private readonly InternetBsOrderOperations _orders;

    /// <summary>The operations that change or read the settings of a domain.</summary>
    private readonly InternetBsSettingsOperations _settings;

    /// <summary>The DNS operations.</summary>
    private readonly InternetBsDnsOperations _dns;

    /// <summary>The e-mail forwarding operations.</summary>
    private readonly InternetBsForwardingOperations _forwarding;

    /// <summary>The operation about the account.</summary>
    private readonly InternetBsAccountOperations _account;

    /// <summary>Initializes the plugin; the host builds it from its configuration and its transport.</summary>
    /// <param name="configuration">Composed configuration carrying the plugin settings.</param>
    /// <param name="logger">Structured logger, also used by the API client.</param>
    /// <param name="transport">The host's transport, the only way the plugin reaches Internet.bs.</param>
    public InternetBsRegistrarPlugin(
        IConfiguration configuration,
        ILogger<InternetBsRegistrarPlugin> logger,
        IPanelTransport transport)
        : this(configuration, logger, transport, InternetBsLimits.ResponseDeadline, TimeProvider.System)
    {
    }

    /// <summary>Initializes the plugin with the deadline and the clock chosen by the caller.</summary>
    /// <param name="configuration">Composed configuration carrying the plugin settings.</param>
    /// <param name="logger">Structured logger, also used by the API client.</param>
    /// <param name="transport">The host's transport, the only way the plugin reaches Internet.bs.</param>
    /// <param name="deadline">The longest a whole call may take.</param>
    /// <param name="time">The clock the deadline of a call runs on.</param>
    internal InternetBsRegistrarPlugin(
        IConfiguration configuration,
        ILogger<InternetBsRegistrarPlugin> logger,
        IPanelTransport transport,
        TimeSpan deadline,
        TimeProvider time)
        : base(PluginId, configuration, logger)
    {
        var api = new InternetBsApiClient(new InternetBsHttp(transport, deadline, time), logger);
        var loader = new InternetBsDomainLoader(api);
        _orders = new InternetBsOrderOperations(api, loader, logger);
        _settings = new InternetBsSettingsOperations(api, loader);
        _dns = new InternetBsDnsOperations(api);
        _forwarding = new InternetBsForwardingOperations(api);
        _account = new InternetBsAccountOperations(api, logger);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarAvailability, RegistrarRefusalReason>> CheckAvailabilityAsync(
        RegistrarAvailabilityContext context,
        CancellationToken ct)
    {
        return _orders.CheckAvailabilityAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> RegisterAsync(
        RegistrarRegisterContext context,
        CancellationToken ct)
    {
        return _orders.RegisterAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> TransferAsync(
        RegistrarTransferContext context,
        CancellationToken ct)
    {
        return _orders.TransferAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> RenewAsync(
        RegistrarRenewContext context,
        CancellationToken ct)
    {
        return _orders.RenewAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> CheckDomainActiveAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return _orders.CheckDomainActiveAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> CancelTransferAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return _orders.CancelTransferAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> InitiateOutgoingTransferAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return _settings.InitiateOutgoingTransferAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarEppCode, RegistrarRefusalReason>> GetEppCodeAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return _settings.GetEppCodeAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> SetNameserversAsync(
        RegistrarNameserversContext context,
        CancellationToken ct)
    {
        return _settings.SetNameserversAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> SetAutoRenewAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        return _settings.SetAutoRenewAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> SetWhoisPrivacyAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        return _settings.SetWhoisPrivacyAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> SetRegistrarLockAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        return _settings.SetRegistrarLockAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarContact, RegistrarRefusalReason>> GetContactAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return _settings.GetContactAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> SetContactAsync(
        RegistrarContactContext context,
        CancellationToken ct)
    {
        return _settings.SetContactAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<IReadOnlyList<RegistrarDnsRecord>, RegistrarRefusalReason>> GetDnsRecordsAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return _dns.GetDnsRecordsAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> AddDnsRecordAsync(
        RegistrarDnsRecordContext context,
        CancellationToken ct)
    {
        return _dns.AddDnsRecordAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> UpdateDnsRecordAsync(
        RegistrarDnsRecordUpdateContext context,
        CancellationToken ct)
    {
        return _dns.UpdateDnsRecordAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> DeleteDnsRecordAsync(
        RegistrarDnsRecordRemovalContext context,
        CancellationToken ct)
    {
        return _dns.DeleteDnsRecordAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<IReadOnlyList<RegistrarTldPricing>, RegistrarRefusalReason>> GetTldPricingAsync(
        RegistrarPricingContext context,
        CancellationToken ct)
    {
        return _orders.GetTldPricingAsync(context, ct);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Internet.bs has no switch for e-mail forwarding as a whole: a domain forwards the addresses it has rules for. So
    /// the switch is not supported; the rules themselves are.
    /// </remarks>
    public Task<OperationResult<RegistrarRefusalReason>> SetEmailForwardingAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        return Task.FromResult(OperationResult<RegistrarRefusalReason>.NotSupported());
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> AddEmailForwardingRuleAsync(
        RegistrarEmailForwardingRuleContext context,
        CancellationToken ct)
    {
        return _forwarding.AddEmailForwardingRuleAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> UpdateEmailForwardingRuleAsync(
        RegistrarEmailForwardingRuleContext context,
        CancellationToken ct)
    {
        return _forwarding.UpdateEmailForwardingRuleAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> DeleteEmailForwardingRuleAsync(
        RegistrarEmailForwardingRemovalContext context,
        CancellationToken ct)
    {
        return _forwarding.DeleteEmailForwardingRuleAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<PanelConnectionTestResult> TestConnectionAsync(
        RegistrarTestConnectionContext context,
        CancellationToken ct)
    {
        return _account.TestConnectionAsync(context, ct);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Reads the saved settings (the status check has no connection to take them from) and runs the connection test
    /// with them. The detail never carries the key, the password or a word Internet.bs wrote.
    /// </remarks>
    public async Task<PluginStatusReport> GetStatusAsync(CancellationToken ct)
    {
        var testMode = bool.TryParse(GetConfig(InternetBsConfigKeys.TestMode), out var saved)
            ? saved
            : InternetBsConfigKeys.TestModeDefault;
        var connection = new RegistrarConnection(
            GetConfig(InternetBsConfigKeys.ApiKey),
            GetConfig(InternetBsConfigKeys.ApiPassword),
            null,
            null,
            testMode);
        var test = await TestConnectionAsync(new RegistrarTestConnectionContext(connection), ct);
        return InternetBsStatusReports.From(test, testMode);
    }
}
