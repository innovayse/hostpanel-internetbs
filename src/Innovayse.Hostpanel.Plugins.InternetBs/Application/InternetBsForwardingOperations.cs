using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.InternetBs.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Application;

/// <summary>
/// The e-mail forwarding rules of a domain. Every change reads the rules first and finds a rule by its source address,
/// so a repeat finds the work done and is <c>AlreadyApplied</c>.
/// </summary>
internal sealed class InternetBsForwardingOperations
{
    /// <summary>The calls to Internet.bs.</summary>
    private readonly IInternetBsApi _api;

    /// <summary>Initializes a new instance of the <see cref="InternetBsForwardingOperations"/> class.</summary>
    /// <param name="api">The calls to Internet.bs.</param>
    public InternetBsForwardingOperations(IInternetBsApi api)
    {
        _api = api;
    }

    /// <summary>Adds a rule, unless a rule with the same source and destination is already there.</summary>
    /// <param name="context">The account, the domain and the rule.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Succeeded</c>, <c>AlreadyApplied</c>, <c>NotFound</c> or a refusal; a source that already forwards elsewhere,
    /// and a source Internet.bs refuses because a DNS record of the zone conflicts with it, are refused.
    /// </returns>
    public async Task<OperationResult<RegistrarRefusalReason>> AddEmailForwardingRuleAsync(
        RegistrarEmailForwardingRuleContext context,
        CancellationToken ct)
    {
        var rules = await LoadAsync(context.Connection, context.Domain, ct);
        if (rules.Failure is { } failure)
        {
            return InternetBsOutcomes.ActionFailure(failure, RegistrarRefusalReason.Other);
        }

        var (target, held) = rules.Value;
        if (Addresses(context.Rule, target.Name) is not { } addresses)
        {
            return Refused();
        }

        var (source, destination) = addresses;

        if (Find(held, source) is { } existing)
        {
            return SameAddress(existing.Destination, destination)
                ? OperationResult<RegistrarRefusalReason>.AlreadyDone()
                : Refused();
        }

        var reply = await _api.AddForwardAsync(target.Connection, source, destination, ct);
        return InternetBsOutcomes.Changed(reply.Failure, RegistrarRefusalReason.Other);
    }

    /// <summary>Changes the destination of the rule that has the given source.</summary>
    /// <param name="context">The account, the domain and the rule with its new destination.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Succeeded</c>, <c>AlreadyApplied</c> when the rule already has the destination, <c>NotFound</c> for a domain
    /// the account does not hold or a rule it does not have, or a refusal.
    /// </returns>
    public async Task<OperationResult<RegistrarRefusalReason>> UpdateEmailForwardingRuleAsync(
        RegistrarEmailForwardingRuleContext context,
        CancellationToken ct)
    {
        var rules = await LoadAsync(context.Connection, context.Domain, ct);
        if (rules.Failure is { } failure)
        {
            return InternetBsOutcomes.ActionFailure(failure, RegistrarRefusalReason.Other);
        }

        var (target, held) = rules.Value;
        if (Addresses(context.Rule, target.Name) is not { } addresses)
        {
            return Refused();
        }

        var (source, destination) = addresses;

        if (Find(held, source) is not { } existing)
        {
            return OperationResult<RegistrarRefusalReason>.NotFound();
        }

        if (SameAddress(existing.Destination, destination))
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        var reply = await _api.UpdateForwardAsync(target.Connection, source, destination, ct);
        return InternetBsOutcomes.Changed(reply.Failure, RegistrarRefusalReason.Other);
    }

    /// <summary>Removes the rule that has the given source; a rule that is already gone is
    /// <c>AlreadyApplied</c>.</summary>
    /// <param name="context">The account, the domain and the source.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c>, <c>AlreadyApplied</c>, <c>NotFound</c> for a domain the account does not hold, or a
    /// refusal.</returns>
    public async Task<OperationResult<RegistrarRefusalReason>> DeleteEmailForwardingRuleAsync(
        RegistrarEmailForwardingRemovalContext context,
        CancellationToken ct)
    {
        var rules = await LoadAsync(context.Connection, context.Domain, ct);
        if (rules.Failure is { } failure)
        {
            return InternetBsOutcomes.ActionFailure(failure, RegistrarRefusalReason.Other);
        }

        var (target, held) = rules.Value;
        if (InternetBsForwardingAddress.Source(context.Source, target.Name) is not { } source)
        {
            return Refused();
        }

        if (Find(held, source) is null)
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        var reply = await _api.RemoveForwardAsync(target.Connection, source, ct);
        return reply.Failure == InternetBsFailure.Missing
            ? OperationResult<RegistrarRefusalReason>.AlreadyDone()
            : InternetBsOutcomes.Changed(reply.Failure, RegistrarRefusalReason.Other);
    }

    /// <summary>Checks the addresses of a rule.</summary>
    /// <param name="rule">The rule the host passes.</param>
    /// <param name="domain">The domain the rule belongs to.</param>
    /// <returns>The full source and the destination, or null when either is not usable.</returns>
    private static (string Source, string Destination)? Addresses(
        RegistrarEmailForwardingRule rule,
        InternetBsDomainName domain)
    {
        var source = InternetBsForwardingAddress.Source(rule.Source, domain);
        var destination = InternetBsForwardingAddress.Destination(rule.Destination);
        return source is null || destination is null ? null : (source, destination);
    }

    /// <summary>Finds the rule of a source address.</summary>
    /// <param name="rules">The rules Internet.bs holds.</param>
    /// <param name="source">The full source address in lower case.</param>
    /// <returns>The rule, or null.</returns>
    private static RegistrarEmailForwardingRule? Find(IReadOnlyList<RegistrarEmailForwardingRule> rules, string source)
    {
        return rules.FirstOrDefault(rule => SameAddress(rule.Source, source));
    }

    /// <summary>Compares two addresses without regard to case.</summary>
    /// <param name="left">One address.</param>
    /// <param name="right">The other address.</param>
    /// <returns>True when they are the same address.</returns>
    private static bool SameAddress(string left, string right)
    {
        return string.Equals(left.Trim(), right.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Checks the account and the domain, then reads the rules.</summary>
    /// <param name="connection">The account as the host hands it over.</param>
    /// <param name="domain">The domain the host names.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The target and its rules, or the failure.</returns>
    private async Task<InternetBsReply<InternetBsForwards>> LoadAsync(
        RegistrarConnection connection,
        RegistrarDomain domain,
        CancellationToken ct)
    {
        var target = InternetBsTarget.Resolve(connection, domain);
        if (target.Failure is { } targetFailure)
        {
            return InternetBsReply<InternetBsForwards>.Refused(targetFailure);
        }

        var rules = await _api.GetForwardsAsync(target.Value.Connection, target.Value.Name, ct);
        return rules.Failure is { } failure
            ? InternetBsReply<InternetBsForwards>.Refused(failure)
            : InternetBsReply<InternetBsForwards>.Answered(new InternetBsForwards(target.Value, rules.Value));
    }

    /// <summary>Builds the generic refusal of a rule that cannot be written.</summary>
    /// <returns>The refusal.</returns>
    private static OperationResult<RegistrarRefusalReason> Refused()
    {
        return OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.Other);
    }
}
