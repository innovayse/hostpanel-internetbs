namespace Innovayse.Hostpanel.Plugins.InternetBs.Domain;

/// <summary>A registration, checked and ready to be sent.</summary>
/// <param name="Name">The domain.</param>
/// <param name="Years">The period, 1 to <see cref="InternetBsLimits.MaxYears"/>.</param>
/// <param name="Private">Whether WHOIS privacy is wanted.</param>
/// <param name="Nameservers">The nameservers, or an empty list to keep the ones Internet.bs assigns.</param>
/// <param name="Contacts">The four contacts.</param>
internal sealed record InternetBsRegistration(
    InternetBsDomainName Name,
    int Years,
    bool Private,
    IReadOnlyList<string> Nameservers,
    InternetBsRoleContacts Contacts);
