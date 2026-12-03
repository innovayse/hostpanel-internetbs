using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Application;

/// <summary>The checked account and the checked domain an operation on one domain runs against.</summary>
/// <param name="Connection">The checked account.</param>
/// <param name="Name">The checked domain.</param>
internal sealed record InternetBsTarget(InternetBsConnection Connection, InternetBsDomainName Name)
{
    /// <summary>Checks the account and the domain the host names.</summary>
    /// <param name="connection">The account as the host hands it over.</param>
    /// <param name="domain">The domain as the host names it.</param>
    /// <returns>
    /// The target, or a failure: access denied for an account that is not usable, not held for a name that cannot be a
    /// domain, because the account cannot hold it either. Nothing is sent in either case.
    /// </returns>
    public static InternetBsReply<InternetBsTarget> Resolve(RegistrarConnection connection, RegistrarDomain domain)
    {
        if (InternetBsConnection.TryCreate(connection) is not { } checkedConnection)
        {
            return InternetBsReply<InternetBsTarget>.Refused(InternetBsFailure.AccessDenied);
        }

        return InternetBsDomainName.TryParse(domain.Name) is { } name
            ? InternetBsReply<InternetBsTarget>.Answered(new InternetBsTarget(checkedConnection, name))
            : InternetBsReply<InternetBsTarget>.Refused(InternetBsFailure.NotHeld);
    }
}
