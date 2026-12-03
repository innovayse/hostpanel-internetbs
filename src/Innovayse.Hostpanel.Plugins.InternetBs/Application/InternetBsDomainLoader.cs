using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.InternetBs.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Application;

/// <summary>
/// Reads the state Internet.bs holds before an operation changes it. Every change starts here, so a repeat finds the
/// work already done and is answered as such, and a domain the account does not hold is told apart from a refusal.
/// </summary>
internal sealed class InternetBsDomainLoader
{
    /// <summary>The calls to Internet.bs.</summary>
    private readonly IInternetBsApi _api;

    /// <summary>Initializes a new instance of the <see cref="InternetBsDomainLoader"/> class.</summary>
    /// <param name="api">The calls to Internet.bs.</param>
    public InternetBsDomainLoader(IInternetBsApi api)
    {
        _api = api;
    }

    /// <summary>Checks the account and the domain, then reads what the account holds for it.</summary>
    /// <param name="connection">The account as the host hands it over.</param>
    /// <param name="domain">The domain the host names.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The target and the domain, or the failure: access denied for an account that is not usable, not held for a name
    /// that cannot be a domain or a domain the account does not hold, or the refusal of Internet.bs.
    /// </returns>
    public async Task<InternetBsReply<InternetBsLoaded>> LoadAsync(
        RegistrarConnection connection,
        RegistrarDomain domain,
        CancellationToken ct)
    {
        var target = InternetBsTarget.Resolve(connection, domain);
        if (target.Failure is { } targetFailure)
        {
            return InternetBsReply<InternetBsLoaded>.Refused(targetFailure);
        }

        var info = await _api.GetDomainAsync(target.Value.Connection, target.Value.Name, ct);
        return info.Failure is { } failure
            ? InternetBsReply<InternetBsLoaded>.Refused(failure)
            : InternetBsReply<InternetBsLoaded>.Answered(new InternetBsLoaded(target.Value, info.Value));
    }
}
