using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.InternetBs.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Application;

/// <summary>
/// The operations that sell a domain: availability, prices, registration, transfer in, renewal, the check on an order
/// that is still being worked on, and the cancel of a transfer. Internet.bs has no idempotency key, so every order
/// reads what the account holds first, and a repeat after a lost answer never buys the same thing twice.
/// </summary>
internal sealed class InternetBsOrderOperations
{
    /// <summary>The name of the read of one domain, for the message of an answer that lacks the expiry.</summary>
    private const string DomainRead = "the domain info";

    /// <summary>The calls to Internet.bs.</summary>
    private readonly IInternetBsApi _api;

    /// <summary>Reads what the account holds before an operation changes it.</summary>
    private readonly InternetBsDomainLoader _loader;

    /// <summary>Where a refused follow-up step of a completed registration is recorded, by its failure only.</summary>
    private readonly ILogger _logger;

    /// <summary>Initializes a new instance of the <see cref="InternetBsOrderOperations"/> class.</summary>
    /// <param name="api">The calls to Internet.bs.</param>
    /// <param name="loader">Reads what the account holds before an operation changes it.</param>
    /// <param name="logger">Where a refused follow-up step of a completed registration is recorded.</param>
    public InternetBsOrderOperations(IInternetBsApi api, InternetBsDomainLoader loader, ILogger logger)
    {
        _api = api;
        _loader = loader;
        _logger = logger;
    }

    /// <summary>Checks whether a domain name can be registered now.</summary>
    /// <param name="context">The account and the name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The availability, or a refusal for an account that is not usable.</returns>
    public async Task<ValueResult<RegistrarAvailability, RegistrarRefusalReason>> CheckAvailabilityAsync(
        RegistrarAvailabilityContext context,
        CancellationToken ct)
    {
        if (InternetBsConnection.TryCreate(context.Connection) is not { } connection)
        {
            return ValueResult<RegistrarAvailability, RegistrarRefusalReason>.Refused(
                RegistrarRefusalReason.AccessDenied);
        }

        if (InternetBsDomainName.TryParse(context.DomainName) is not { } name)
        {
            return ValueResult<RegistrarAvailability, RegistrarRefusalReason>.Done(
                new RegistrarAvailability(false) { Reason = RegistrarAvailabilityReason.InvalidName });
        }

        var reply = await _api.CheckAsync(connection, name, ct);
        return reply.Failure is { } failure
            ? InternetBsOutcomes.ValueFailure<RegistrarAvailability>(failure, RegistrarRefusalReason.Other)
            : ValueResult<RegistrarAvailability, RegistrarRefusalReason>.Done(reply.Value);
    }

    /// <summary>Reads the prices of the account for every top level domain.</summary>
    /// <param name="context">The account.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The price list, or a refusal.</returns>
    public async Task<ValueResult<IReadOnlyList<RegistrarTldPricing>, RegistrarRefusalReason>> GetTldPricingAsync(
        RegistrarPricingContext context,
        CancellationToken ct)
    {
        if (InternetBsConnection.TryCreate(context.Connection) is not { } connection)
        {
            return ValueResult<IReadOnlyList<RegistrarTldPricing>, RegistrarRefusalReason>.Refused(
                RegistrarRefusalReason.AccessDenied);
        }

        var reply = await _api.GetPriceListAsync(connection, ct);
        return reply.Failure is { } failure
            ? InternetBsOutcomes.ValueFailure<IReadOnlyList<RegistrarTldPricing>>(failure, RegistrarRefusalReason.Other)
            : ValueResult<IReadOnlyList<RegistrarTldPricing>, RegistrarRefusalReason>.Done(reply.Value);
    }

    /// <summary>Registers a domain, unless the account already holds it.</summary>
    /// <param name="context">The account, the name, the period, the options and the contacts.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The order, <c>AlreadyApplied</c> for a domain the account holds, or a refusal.</returns>
    public async Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> RegisterAsync(
        RegistrarRegisterContext context,
        CancellationToken ct)
    {
        if (InternetBsConnection.TryCreate(context.Connection) is not { } connection)
        {
            return Refused(RegistrarRefusalReason.AccessDenied);
        }

        // The plugin has no confirmed way to send the attributes of a registry, and would otherwise buy the domain
        // without them.
        if (context.ExtendedAttributes.Count > 0)
        {
            return Refused(RegistrarRefusalReason.TldNotSupported);
        }

        if (InternetBsDomainName.TryParse(context.DomainName) is not { } name)
        {
            return Refused(RegistrarRefusalReason.DomainUnavailable);
        }

        if (context.Years is < InternetBsLimits.MinYears or > InternetBsLimits.MaxYears)
        {
            return Refused(RegistrarRefusalReason.Other);
        }

        var contacts = InternetBsRoleContacts.Of(context.Contact, context.RoleContacts);
        if (!contacts.IsComplete())
        {
            return Refused(RegistrarRefusalReason.ContactInvalid);
        }

        if (InternetBsNameservers.Normalize(context.Nameservers) is not { } nameservers)
        {
            return Refused(RegistrarRefusalReason.NameserverInvalid);
        }

        var held = await _api.GetDomainAsync(connection, name, ct);
        if (held.Failure is { } heldFailure && heldFailure != InternetBsFailure.NotHeld)
        {
            return InternetBsOutcomes.ValueFailure<RegistrarOrder>(heldFailure, RegistrarRefusalReason.Other);
        }

        if (held.Failure is null)
        {
            // A repeat after a lost answer: the domain is in the account, so nothing is bought again, and the
            // automatic renewal the first attempt may not have reached is set now.
            await ApplyAutoRenewAsync(connection, held.Value, context.AutoRenew, ct);
            return ValueResult<RegistrarOrder, RegistrarRefusalReason>.AlreadyDone(OrderOf(held.Value));
        }

        var registration = new InternetBsRegistration(name, context.Years, context.WhoisPrivacy, nameservers, contacts);
        var reply = await _api.RegisterAsync(connection, registration, ct);
        if (reply.Failure == InternetBsFailure.AlreadyExists
            && await HeldAsync(connection, name, ct) is { } raced)
        {
            // Another attempt registered it between the read and the order: the account holds it, nothing is bought.
            await ApplyAutoRenewAsync(connection, raced, context.AutoRenew, ct);
            return ValueResult<RegistrarOrder, RegistrarRefusalReason>.AlreadyDone(OrderOf(raced));
        }

        if (reply.Failure is { } failure)
        {
            return InternetBsOutcomes.ValueFailure<RegistrarOrder>(failure, RegistrarRefusalReason.Other);
        }

        if (context.AutoRenew)
        {
            await SwitchAutoRenewAsync(connection, name, ct);
        }

        return ValueResult<RegistrarOrder, RegistrarRefusalReason>.Done(
            new RegistrarOrder(name.Name, reply.Value.ExpiresAt, reply.Value.Pending));
    }

    /// <summary>Starts an incoming transfer, unless the account already holds the domain.</summary>
    /// <param name="context">The account, the name, the authorization code and the contacts.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The order, <c>AlreadyApplied</c> for a transfer under way or done, or a refusal.</returns>
    public async Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> TransferAsync(
        RegistrarTransferContext context,
        CancellationToken ct)
    {
        if (InternetBsConnection.TryCreate(context.Connection) is not { } connection)
        {
            return Refused(RegistrarRefusalReason.AccessDenied);
        }

        if (context.ExtendedAttributes.Count > 0)
        {
            return Refused(RegistrarRefusalReason.TldNotSupported);
        }

        if (InternetBsDomainName.TryParse(context.DomainName) is not { } name)
        {
            return Refused(RegistrarRefusalReason.DomainUnavailable);
        }

        // The transfer command takes no period, so a transfer for more years cannot be ordered as asked.
        if (context.Years != InternetBsLimits.TransferYears)
        {
            return Refused(RegistrarRefusalReason.Other);
        }

        if (string.IsNullOrWhiteSpace(context.EppCode))
        {
            return Refused(RegistrarRefusalReason.EppCodeInvalid);
        }

        var contacts = InternetBsRoleContacts.Of(context.Contact, context.RoleContacts);
        if (!contacts.IsComplete())
        {
            return Refused(RegistrarRefusalReason.ContactInvalid);
        }

        var held = await _api.GetDomainAsync(connection, name, ct);
        if (held.Failure is null)
        {
            return ValueResult<RegistrarOrder, RegistrarRefusalReason>.AlreadyDone(OrderOf(held.Value));
        }

        if (held.Failure is { } heldFailure && heldFailure != InternetBsFailure.NotHeld)
        {
            return InternetBsOutcomes.ValueFailure<RegistrarOrder>(heldFailure, RegistrarRefusalReason.Other);
        }

        var transfer = new InternetBsTransfer(name, context.EppCode.Trim(), context.WhoisPrivacy, contacts);
        var reply = await _api.TransferAsync(connection, transfer, ct);
        if (reply.Failure == InternetBsFailure.AlreadyExists
            && await HeldAsync(connection, name, ct) is { } raced)
        {
            // Another attempt started the transfer between the read and the order.
            return ValueResult<RegistrarOrder, RegistrarRefusalReason>.AlreadyDone(OrderOf(raced));
        }

        return reply.Failure is { } failure
            ? InternetBsOutcomes.ValueFailure<RegistrarOrder>(failure, RegistrarRefusalReason.Other)
            : ValueResult<RegistrarOrder, RegistrarRefusalReason>.Done(new RegistrarOrder(name.Name, null, true));
    }

    /// <summary>Renews a domain, unless its expiry already shows the renewal.</summary>
    /// <param name="context">The account, the domain, the years and the expiry the host holds.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The order, <c>AlreadyApplied</c> when the expiry is already there, <c>NotFound</c> or a
    /// refusal.</returns>
    /// <exception cref="InternetBsUnexpectedReplyException"> The host holds an expiry but Internet.bs shows none for
    /// the domain, so whether the renewal was done is not known. </exception>
    public async Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> RenewAsync(
        RegistrarRenewContext context,
        CancellationToken ct)
    {
        if (context.Years is < InternetBsLimits.MinYears or > InternetBsLimits.MaxYears)
        {
            return Refused(RegistrarRefusalReason.Other);
        }

        var loaded = await _loader.LoadAsync(context.Connection, context.Domain, ct);
        if (loaded.Failure is { } loadFailure)
        {
            return InternetBsOutcomes.ValueFailure<RegistrarOrder>(loadFailure, RegistrarRefusalReason.Other);
        }

        var (target, info) = loaded.Value;
        if (context.CurrentExpiresAt is { } held)
        {
            var expires = info.ExpiresAt
                ?? throw new InternetBsUnexpectedReplyException(DomainRead, "the domain shows no expiry");

            // Internet.bs shows the expiry as a date, so the comparison is made on dates.
            if (expires.UtcDateTime.Date >= held.AddYears(context.Years).UtcDateTime.Date)
            {
                return ValueResult<RegistrarOrder, RegistrarRefusalReason>.AlreadyDone(
                    new RegistrarOrder(target.Name.Name, expires, false));
            }
        }

        var reply = await _api.RenewAsync(target.Connection, target.Name, context.Years, ct);
        return reply.Failure is { } failure
            ? InternetBsOutcomes.ValueFailure<RegistrarOrder>(failure, RegistrarRefusalReason.Other)
            : ValueResult<RegistrarOrder, RegistrarRefusalReason>.Done(
                new RegistrarOrder(target.Name.Name, reply.Value.ExpiresAt, reply.Value.Pending));
    }

    /// <summary>Asks whether a registration or a transfer Internet.bs accepted is now active.</summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The order, still polling while Internet.bs works; <c>NotFound</c> or a refusal.</returns>
    public async Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> CheckDomainActiveAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadAsync(context.Connection, context.Domain, ct);
        return loaded.Failure is { } failure
            ? InternetBsOutcomes.ValueFailure<RegistrarOrder>(failure, RegistrarRefusalReason.Other)
            : ValueResult<RegistrarOrder, RegistrarRefusalReason>.Done(OrderOf(loaded.Value.Info));
    }

    /// <summary>Cancels an incoming transfer that is still under way.</summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Succeeded</c>; <c>AlreadyApplied</c> when no transfer is under way and the domain is not active in the
    /// account; a refusal as not transferable for a domain the transfer already brought in; <c>NotFound</c> for a
    /// domain the account does not hold.
    /// </returns>
    public async Task<OperationResult<RegistrarRefusalReason>> CancelTransferAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadAsync(context.Connection, context.Domain, ct);
        if (loaded.Failure is { } loadFailure)
        {
            return InternetBsOutcomes.ActionFailure(loadFailure, RegistrarRefusalReason.Other);
        }

        var (target, info) = loaded.Value;
        return info.State switch
        {
            InternetBsDomainState.PendingTransfer => InternetBsOutcomes.Changed(
                (await _api.CancelTransferAsync(target.Connection, target.Name, ct)).Failure,
                RegistrarRefusalReason.TransferNotAllowed),
            InternetBsDomainState.Active => OperationResult<RegistrarRefusalReason>.Refused(
                RegistrarRefusalReason.TransferNotAllowed),
            InternetBsDomainState.Pending => OperationResult<RegistrarRefusalReason>.AlreadyDone(),
            _ => throw new ArgumentOutOfRangeException(nameof(context), info.State, "Not a domain state."),
        };
    }

    /// <summary>Reads the domain once more after Internet.bs said it already exists.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="name">The domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>What the account holds, or null when the account does not hold it or the read was refused.</returns>
    private async Task<InternetBsDomainInfo?> HeldAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        CancellationToken ct)
    {
        var held = await _api.GetDomainAsync(connection, name, ct);
        return held.Failure is null ? held.Value : null;
    }

    /// <summary>Builds the order of a domain the account holds.</summary>
    /// <param name="info">What the account holds.</param>
    /// <returns>The order, polling while the domain is not active; the domain name is the reference.</returns>
    private static RegistrarOrder OrderOf(InternetBsDomainInfo info)
    {
        return new RegistrarOrder(info.Name.Name, info.ExpiresAt, info.State != InternetBsDomainState.Active);
    }

    /// <summary>Sets the automatic renewal of a domain the account already holds, when it differs from the
    /// wish.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="info">What the account holds.</param>
    /// <param name="wanted">Whether the host asked for automatic renewal.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the switch was sent or was not needed.</returns>
    private async Task ApplyAutoRenewAsync(
        InternetBsConnection connection,
        InternetBsDomainInfo info,
        bool wanted,
        CancellationToken ct)
    {
        if (wanted && !info.AutoRenew && info.State == InternetBsDomainState.Active)
        {
            await SwitchAutoRenewAsync(connection, info.Name, ct);
        }
    }

    /// <summary>
    /// Switches automatic renewal on after a registration. The registration command has no confirmed parameter for it,
    /// so it is a second call. The domain is bought whatever this call answers, so a refusal is logged and does not
    /// turn the order into a failure; a call that throws leaves the order to the host's retry, which finds the domain
    /// held and switches the renewal on then.
    /// </summary>
    /// <param name="connection">The account.</param>
    /// <param name="name">The domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the switch was answered.</returns>
    private async Task SwitchAutoRenewAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        CancellationToken ct)
    {
        var reply = await _api.SetAutoRenewAsync(connection, name, true, ct);
        if (reply.Failure is { } failure)
        {
            _logger.LogWarning(
                "Internet.bs registered the domain but refused to switch automatic renewal on: {Failure}.",
                failure);
        }
    }

    /// <summary>Builds a refusal.</summary>
    /// <param name="reason">The reason.</param>
    /// <returns>The refusal.</returns>
    private static ValueResult<RegistrarOrder, RegistrarRefusalReason> Refused(RegistrarRefusalReason reason)
    {
        return ValueResult<RegistrarOrder, RegistrarRefusalReason>.Refused(reason);
    }
}
