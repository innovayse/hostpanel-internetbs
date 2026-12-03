using Hostpanel.Sdk.Plugins.Registrar;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Domain;

/// <summary>
/// The four contacts Internet.bs keeps for a domain. Its registration, transfer and update commands take every role
/// with its own field prefix, and a registration is refused when a role is missing. Each contact prints masked.
/// </summary>
/// <param name="Registrant">The owner of the domain.</param>
/// <param name="Admin">The administrative contact.</param>
/// <param name="Technical">The technical contact.</param>
/// <param name="Billing">The billing contact.</param>
internal sealed record InternetBsRoleContacts(
    RegistrarContact Registrant,
    RegistrarContact Admin,
    RegistrarContact Technical,
    RegistrarContact Billing)
{
    /// <summary>Builds the four contacts from what the host passes; a role it has no contact for gets the
    /// registrant.</summary>
    /// <param name="registrant">The registrant.</param>
    /// <param name="roles">The contacts of the other roles, each of them optional.</param>
    /// <returns>The four contacts.</returns>
    public static InternetBsRoleContacts Of(RegistrarContact registrant, RegistrarRoleContacts roles)
    {
        return new InternetBsRoleContacts(
            registrant,
            roles.AdminOr(registrant),
            roles.TechnicalOr(registrant),
            roles.BillingOr(registrant));
    }

    /// <summary>Gets the four contacts in the order Internet.bs lists the roles.</summary>
    public IReadOnlyList<RegistrarContact> All => [Registrant, Admin, Technical, Billing];

    /// <summary>
    /// Tells whether every contact has what the registration command of the test environment refused to go without: a
    /// first and a last name, an e-mail address and a two letter country, and also a
    /// phone number in the +CC.NNNN form, a street, a city and a
    /// postal code, which a postal address needs.
    /// </summary>
    /// <returns>True when all four contacts are complete.</returns>
    public bool IsComplete()
    {
        return All.All(IsComplete);
    }

    /// <summary>Tells whether the four contacts equal four others, role by role.</summary>
    /// <param name="other">The other contacts.</param>
    /// <returns>True when each role holds the same contact.</returns>
    public bool SameAs(InternetBsRoleContacts other)
    {
        return InternetBsContactMatch.Same(Registrant, other.Registrant)
            && InternetBsContactMatch.Same(Admin, other.Admin)
            && InternetBsContactMatch.Same(Technical, other.Technical)
            && InternetBsContactMatch.Same(Billing, other.Billing);
    }

    /// <summary>Tells whether one contact is complete.</summary>
    /// <param name="contact">The contact.</param>
    /// <returns>True when the required members hold text and the country is two ASCII letters.</returns>
    private static bool IsComplete(RegistrarContact contact)
    {
        string[] required =
        [
            contact.FirstName, contact.LastName, contact.Email, InternetBsPhone.Format(contact) ?? string.Empty,
            contact.Address1, contact.City,
            contact.PostalCode,
        ];
        var country = contact.Country?.Trim() ?? string.Empty;
        return required.All(value => !string.IsNullOrWhiteSpace(value))
            && country.Length == 2
            && country.All(char.IsAsciiLetter);
    }
}
