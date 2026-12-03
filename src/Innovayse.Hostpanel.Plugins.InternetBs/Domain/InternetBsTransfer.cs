using System.Text;
using Hostpanel.Sdk.Plugins.Diagnostics;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Domain;

/// <summary>An incoming transfer, checked and ready to be sent.</summary>
/// <param name="Name">The domain.</param>
/// <param name="AuthCode">The authorization code of the losing registrar. Secret.</param>
/// <param name="Private">Whether WHOIS privacy is wanted.</param>
/// <param name="Contacts">The four contacts.</param>
internal sealed record InternetBsTransfer(
    InternetBsDomainName Name,
    string AuthCode,
    bool Private,
    InternetBsRoleContacts Contacts)
{
    /// <summary>Prints the record without the authorization code.</summary>
    /// <param name="builder">The builder the generated ToString is assembling.</param>
    /// <returns>Always true: members are written.</returns>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Name = ").Append(Name.Name);
        builder.Append(", AuthCode = ").Append(SecretMask.Text);
        builder.Append(", Private = ").Append(Private);
        builder.Append(", Contacts = ").Append(Contacts);
        return true;
    }
}
