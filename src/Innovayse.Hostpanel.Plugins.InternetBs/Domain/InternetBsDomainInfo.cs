using System.Text;
using Hostpanel.Sdk.Plugins.Diagnostics;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Domain;

/// <summary>What the account holds for one domain, as the domain info command answers it.</summary>
/// <param name="Name">The domain.</param>
/// <param name="State">Where the domain stands.</param>
/// <param name="ExpiresAt">The expiry, at midnight UTC of the day Internet.bs shows, or null while it shows
/// none.</param>
/// <param name="Locked">Whether the registrar lock is on.</param>
/// <param name="AutoRenew">Whether automatic renewal is on.</param>
/// <param name="Private">Whether WHOIS privacy is on, fully or partly.</param>
/// <param name="Nameservers">The nameservers, empty when Internet.bs lists none.</param>
/// <param name="Contacts">The four contacts, or null while Internet.bs shows none (a transfer under way).</param>
/// <param name="AuthCode">The authorization code, or null when Internet.bs shows none. Secret.</param>
internal sealed record InternetBsDomainInfo(
    InternetBsDomainName Name,
    InternetBsDomainState State,
    DateTimeOffset? ExpiresAt,
    bool Locked,
    bool AutoRenew,
    bool Private,
    IReadOnlyList<string> Nameservers,
    InternetBsRoleContacts? Contacts,
    string? AuthCode)
{
    /// <summary>Prints the record without the contacts and the authorization code.</summary>
    /// <param name="builder">The builder the generated ToString is assembling.</param>
    /// <returns>Always true: members are written.</returns>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Name = ").Append(Name.Name);
        builder.Append(", State = ").Append(State);
        builder.Append(", ExpiresAt = ").Append(ExpiresAt);
        builder.Append(", Locked = ").Append(Locked);
        builder.Append(", AutoRenew = ").Append(AutoRenew);
        builder.Append(", Private = ").Append(Private);
        builder.Append(", Contacts = ").Append(SecretMask.Text);
        builder.Append(", AuthCode = ").Append(SecretMask.Text);
        return true;
    }
}
