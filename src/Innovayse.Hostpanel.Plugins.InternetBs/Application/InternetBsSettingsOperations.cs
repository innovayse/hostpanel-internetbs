using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.InternetBs.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Application;

/// <summary>
/// The operations that read or change the settings of a domain: the authorization code, the outgoing transfer, the
/// nameservers, automatic renewal, WHOIS privacy, the registrar lock and the contacts. Every change reads the domain
/// first, so a domain already in the wanted state is <c>AlreadyApplied</c> and nothing is sent.
/// </summary>
internal sealed class InternetBsSettingsOperations
{
    /// <summary>The calls to Internet.bs.</summary>
    private readonly IInternetBsApi _api;

    /// <summary>Reads what the account holds before an operation changes it.</summary>
    private readonly InternetBsDomainLoader _loader;

    /// <summary>Initializes a new instance of the <see cref="InternetBsSettingsOperations"/> class.</summary>
    /// <param name="api">The calls to Internet.bs.</param>
    /// <param name="loader">Reads what the account holds before an operation changes it.</param>
    public InternetBsSettingsOperations(IInternetBsApi api, InternetBsDomainLoader loader)
    {
        _api = api;
        _loader = loader;
    }

    /// <summary>Reads the authorization code of a domain.</summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The code, <c>NotFound</c>, or a refusal as not transferable when Internet.bs shows no code.</returns>
    public async Task<ValueResult<RegistrarEppCode, RegistrarRefusalReason>> GetEppCodeAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadAsync(context.Connection, context.Domain, ct);
        if (loaded.Failure is { } failure)
        {
            return InternetBsOutcomes.ValueFailure<RegistrarEppCode>(failure, RegistrarRefusalReason.Other);
        }

        return loaded.Value.Info.AuthCode is { Length: > 0 } code
            ? ValueResult<RegistrarEppCode, RegistrarRefusalReason>.Done(new RegistrarEppCode(code))
            : ValueResult<RegistrarEppCode, RegistrarRefusalReason>.Refused(
                RegistrarRefusalReason.TransferNotAllowed);
    }

    /// <summary>
    /// Prepares a domain to leave for another registrar by switching its registrar lock off; the gaining registrar then
    /// needs the authorization code, which <see cref="GetEppCodeAsync"/> reads.
    /// </summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c>, <c>AlreadyApplied</c> for a domain that is not locked, <c>NotFound</c> or a
    /// refusal.</returns>
    public Task<OperationResult<RegistrarRefusalReason>> InitiateOutgoingTransferAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return SetRegistrarLockAsync(new RegistrarFlagContext(context.Connection, context.Domain, false), ct);
    }

    /// <summary>Replaces the nameservers of a domain.</summary>
    /// <param name="context">The account, the domain and the nameservers.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c>, <c>AlreadyApplied</c> for the same servers in any order, <c>NotFound</c> or a
    /// refusal.</returns>
    public async Task<OperationResult<RegistrarRefusalReason>> SetNameserversAsync(
        RegistrarNameserversContext context,
        CancellationToken ct)
    {
        if (InternetBsNameservers.Normalize(context.Nameservers) is not { Count: > 0 } nameservers)
        {
            return OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.NameserverInvalid);
        }

        var loaded = await _loader.LoadAsync(context.Connection, context.Domain, ct);
        if (loaded.Failure is { } failure)
        {
            return InternetBsOutcomes.ActionFailure(failure, RegistrarRefusalReason.NameserverInvalid);
        }

        var (target, info) = loaded.Value;
        if (InternetBsNameservers.SameSet(info.Nameservers, nameservers))
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        var reply = await _api.SetNameserversAsync(target.Connection, target.Name, nameservers, ct);
        return InternetBsOutcomes.Changed(reply.Failure, RegistrarRefusalReason.NameserverInvalid);
    }

    /// <summary>Switches automatic renewal of a domain.</summary>
    /// <param name="context">The account, the domain and the wanted state.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c>, <c>AlreadyApplied</c>, <c>NotFound</c> or a refusal.</returns>
    public async Task<OperationResult<RegistrarRefusalReason>> SetAutoRenewAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadAsync(context.Connection, context.Domain, ct);
        if (loaded.Failure is { } failure)
        {
            return InternetBsOutcomes.ActionFailure(failure, RegistrarRefusalReason.Other);
        }

        var (target, info) = loaded.Value;
        if (info.AutoRenew == context.Enabled)
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        var reply = await _api.SetAutoRenewAsync(target.Connection, target.Name, context.Enabled, ct);
        return InternetBsOutcomes.Changed(reply.Failure, RegistrarRefusalReason.Other);
    }

    /// <summary>Switches WHOIS privacy of a domain; on means full privacy.</summary>
    /// <param name="context">The account, the domain and the wanted state.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Succeeded</c>, <c>AlreadyApplied</c> (partial privacy counts as on), <c>NotFound</c> or a refusal.
    /// </returns>
    public async Task<OperationResult<RegistrarRefusalReason>> SetWhoisPrivacyAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadAsync(context.Connection, context.Domain, ct);
        if (loaded.Failure is { } failure)
        {
            return InternetBsOutcomes.ActionFailure(failure, RegistrarRefusalReason.Other);
        }

        var (target, info) = loaded.Value;
        if (info.Private == context.Enabled)
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        var reply = await _api.SetPrivacyAsync(target.Connection, target.Name, context.Enabled, ct);
        return InternetBsOutcomes.Changed(reply.Failure, RegistrarRefusalReason.Other);
    }

    /// <summary>Switches the registrar lock of a domain.</summary>
    /// <param name="context">The account, the domain and the wanted state.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c>, <c>AlreadyApplied</c>, <c>NotFound</c> or a refusal.</returns>
    public async Task<OperationResult<RegistrarRefusalReason>> SetRegistrarLockAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadAsync(context.Connection, context.Domain, ct);
        if (loaded.Failure is { } failure)
        {
            return InternetBsOutcomes.ActionFailure(failure, RegistrarRefusalReason.Other);
        }

        var (target, info) = loaded.Value;
        if (info.Locked == context.Enabled)
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        var reply = await _api.SetLockAsync(target.Connection, target.Name, context.Enabled, ct);
        return InternetBsOutcomes.Changed(reply.Failure, RegistrarRefusalReason.Other);
    }

    /// <summary>Reads the registrant of a domain.</summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The registrant, <c>NotFound</c> or a refusal.</returns>
    /// <exception cref="InternetBsUnexpectedReplyException">The domain shows no contacts.</exception>
    public async Task<ValueResult<RegistrarContact, RegistrarRefusalReason>> GetContactAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadAsync(context.Connection, context.Domain, ct);
        if (loaded.Failure is { } failure)
        {
            return InternetBsOutcomes.ValueFailure<RegistrarContact>(failure, RegistrarRefusalReason.Other);
        }

        var contacts = loaded.Value.Info.Contacts
            ?? throw new InternetBsUnexpectedReplyException("the domain info", "the domain shows no contacts");
        return ValueResult<RegistrarContact, RegistrarRefusalReason>.Done(contacts.Registrant);
    }

    /// <summary>Replaces the four contacts of a domain.</summary>
    /// <param name="context">The account, the domain, the registrant and the contacts of the other roles.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Succeeded</c>, <c>AlreadyApplied</c> when Internet.bs shows the four wanted contacts, <c>NotFound</c> or a
    /// refusal; a change that carries attributes of the registry is refused as not supported for the domain.
    /// </returns>
    public async Task<OperationResult<RegistrarRefusalReason>> SetContactAsync(
        RegistrarContactContext context,
        CancellationToken ct)
    {
        if (context.ExtendedAttributes.Count > 0)
        {
            return OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.TldNotSupported);
        }

        var contacts = InternetBsRoleContacts.Of(context.Contact, context.RoleContacts);
        if (!contacts.IsComplete())
        {
            return OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.ContactInvalid);
        }

        var loaded = await _loader.LoadAsync(context.Connection, context.Domain, ct);
        if (loaded.Failure is { } failure)
        {
            return InternetBsOutcomes.ActionFailure(failure, RegistrarRefusalReason.ContactInvalid);
        }

        var (target, info) = loaded.Value;
        if (info.Contacts is { } held && contacts.SameAs(held))
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        var reply = await _api.SetContactsAsync(target.Connection, target.Name, contacts, ct);
        return InternetBsOutcomes.Changed(reply.Failure, RegistrarRefusalReason.ContactInvalid);
    }
}
