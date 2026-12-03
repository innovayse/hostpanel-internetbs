using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.InternetBs.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Application;

/// <summary>
/// The DNS records of a zone Internet.bs hosts. Internet.bs gives a record no id, so every change reads the zone first
/// and finds the record by its type, host and value; a repeat finds the work done and is <c>AlreadyApplied</c>.
/// </summary>
internal sealed class InternetBsDnsOperations
{
    /// <summary>The calls to Internet.bs.</summary>
    private readonly IInternetBsApi _api;

    /// <summary>Initializes a new instance of the <see cref="InternetBsDnsOperations"/> class.</summary>
    /// <param name="api">The calls to Internet.bs.</param>
    public InternetBsDnsOperations(IInternetBsApi api)
    {
        _api = api;
    }

    /// <summary>Reads the records of a zone, of the supported types.</summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The records, <c>NotFound</c> or a refusal.</returns>
    public async Task<ValueResult<IReadOnlyList<RegistrarDnsRecord>, RegistrarRefusalReason>> GetDnsRecordsAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        var zone = await LoadAsync(context.Connection, context.Domain, ct);
        return zone.Failure is { } failure
            ? InternetBsOutcomes.ValueFailure<IReadOnlyList<RegistrarDnsRecord>>(failure, RegistrarRefusalReason.Other)
            : ValueResult<IReadOnlyList<RegistrarDnsRecord>, RegistrarRefusalReason>.Done(zone.Value.Records);
    }

    /// <summary>Adds a record, unless it is already there.</summary>
    /// <param name="context">The account, the domain and the record.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c>, <c>AlreadyApplied</c>, <c>NotFound</c> or a refusal.</returns>
    public async Task<OperationResult<RegistrarRefusalReason>> AddDnsRecordAsync(
        RegistrarDnsRecordContext context,
        CancellationToken ct)
    {
        if (!InternetBsDnsRecords.CanWrite(context.Record))
        {
            return Invalid();
        }

        var zone = await LoadAsync(context.Connection, context.Domain, ct);
        if (zone.Failure is { } failure)
        {
            return InternetBsOutcomes.ActionFailure(failure, RegistrarRefusalReason.DnsRecordInvalid);
        }

        var (target, records) = zone.Value;
        if (InternetBsDnsRecords.FullName(context.Record.Host, target.Name) is null)
        {
            return Invalid();
        }

        if (records.Any(held => InternetBsDnsRecords.Exact(held, context.Record, target.Name)))
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        var reply = await _api.AddRecordAsync(target.Connection, target.Name, context.Record, ct);
        return InternetBsOutcomes.Changed(reply.Failure, RegistrarRefusalReason.DnsRecordInvalid);
    }

    /// <summary>
    /// Changes a record. A change of the value, the time to live or the priority is one update; a change of the type or
    /// the host adds the new record first and then removes the old one, so an interruption never loses it and a repeat
    /// finishes the move.
    /// </summary>
    /// <param name="context">The account, the domain, the record as it is and as it should be.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Succeeded</c>, <c>AlreadyApplied</c> when the zone already shows the result, <c>NotFound</c> for a domain the
    /// account does not hold, or a refusal, also for a record to change that is not in the zone.
    /// </returns>
    public async Task<OperationResult<RegistrarRefusalReason>> UpdateDnsRecordAsync(
        RegistrarDnsRecordUpdateContext context,
        CancellationToken ct)
    {
        if (!InternetBsDnsRecords.IsSupported(context.Current.Type) || !InternetBsDnsRecords.CanWrite(context.Updated))
        {
            return Invalid();
        }

        var zone = await LoadAsync(context.Connection, context.Domain, ct);
        if (zone.Failure is { } failure)
        {
            return InternetBsOutcomes.ActionFailure(failure, RegistrarRefusalReason.DnsRecordInvalid);
        }

        var (target, records) = zone.Value;
        if (InternetBsDnsRecords.FullName(context.Current.Host, target.Name) is null
            || InternetBsDnsRecords.FullName(context.Updated.Host, target.Name) is null)
        {
            return Invalid();
        }

        var current = records.FirstOrDefault(held => InternetBsDnsRecords.Same(held, context.Current, target.Name));
        var updatedThere = records.Any(held => InternetBsDnsRecords.Exact(held, context.Updated, target.Name));
        var sameRecord = InternetBsDnsRecords.Same(context.Current, context.Updated, target.Name);
        if (updatedThere && (current is null || sameRecord))
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        if (InternetBsDnsRecords.SameSet(context.Current, context.Updated, target.Name))
        {
            if (current is null)
            {
                return Invalid();
            }

            var reply = await _api.UpdateRecordAsync(target.Connection, target.Name, current, context.Updated, ct);
            return InternetBsOutcomes.Changed(reply.Failure, RegistrarRefusalReason.DnsRecordInvalid);
        }

        return await MoveAsync(target, current, context.Updated, updatedThere, ct);
    }

    /// <summary>Removes a record; a record that is already gone is <c>AlreadyApplied</c>.</summary>
    /// <param name="context">The account, the domain and the record.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c>, <c>AlreadyApplied</c>, <c>NotFound</c> or a refusal.</returns>
    public async Task<OperationResult<RegistrarRefusalReason>> DeleteDnsRecordAsync(
        RegistrarDnsRecordRemovalContext context,
        CancellationToken ct)
    {
        var zone = await LoadAsync(context.Connection, context.Domain, ct);
        if (zone.Failure is { } failure)
        {
            return InternetBsOutcomes.ActionFailure(failure, RegistrarRefusalReason.DnsRecordInvalid);
        }

        var (target, records) = zone.Value;
        var held = records.FirstOrDefault(record => InternetBsDnsRecords.Same(record, context.Record, target.Name));
        if (held is null)
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        var reply = await _api.RemoveRecordAsync(target.Connection, target.Name, held, ct);
        return reply.Failure == InternetBsFailure.Missing
            ? OperationResult<RegistrarRefusalReason>.AlreadyDone()
            : InternetBsOutcomes.Changed(reply.Failure, RegistrarRefusalReason.DnsRecordInvalid);
    }

    /// <summary>Moves a record to another type or host: the new one is added first, then the old one removed.</summary>
    /// <param name="target">The account and the domain.</param>
    /// <param name="current">The old record as the zone holds it, or null when it is gone already.</param>
    /// <param name="updated">The new record.</param>
    /// <param name="updatedThere">Whether the zone already holds the new record.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c>, or the first refusal; a missing old record with no new one is a refusal.</returns>
    private async Task<OperationResult<RegistrarRefusalReason>> MoveAsync(
        InternetBsTarget target,
        RegistrarDnsRecord? current,
        RegistrarDnsRecord updated,
        bool updatedThere,
        CancellationToken ct)
    {
        if (current is null)
        {
            return Invalid();
        }

        if (!updatedThere)
        {
            var added = await _api.AddRecordAsync(target.Connection, target.Name, updated, ct);
            if (added.Failure is { } addFailure)
            {
                return InternetBsOutcomes.ActionFailure(addFailure, RegistrarRefusalReason.DnsRecordInvalid);
            }
        }

        var removed = await _api.RemoveRecordAsync(target.Connection, target.Name, current, ct);
        return removed.Failure == InternetBsFailure.Missing
            ? OperationResult<RegistrarRefusalReason>.Done()
            : InternetBsOutcomes.Changed(removed.Failure, RegistrarRefusalReason.DnsRecordInvalid);
    }

    /// <summary>Checks the account and the domain, then reads the zone.</summary>
    /// <param name="connection">The account as the host hands it over.</param>
    /// <param name="domain">The domain the host names.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The target and its records, or the failure.</returns>
    private async Task<InternetBsReply<InternetBsZone>> LoadAsync(
        RegistrarConnection connection,
        RegistrarDomain domain,
        CancellationToken ct)
    {
        var target = InternetBsTarget.Resolve(connection, domain);
        if (target.Failure is { } targetFailure)
        {
            return InternetBsReply<InternetBsZone>.Refused(targetFailure);
        }

        var records = await _api.GetRecordsAsync(target.Value.Connection, target.Value.Name, ct);
        return records.Failure is { } failure
            ? InternetBsReply<InternetBsZone>.Refused(failure)
            : InternetBsReply<InternetBsZone>.Answered(new InternetBsZone(target.Value, records.Value));
    }

    /// <summary>Builds the refusal of a record that cannot be written.</summary>
    /// <returns>The refusal.</returns>
    private static OperationResult<RegistrarRefusalReason> Invalid()
    {
        return OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.DnsRecordInvalid);
    }
}
