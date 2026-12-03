using System.Text.Json;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain.Enums;
using Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure.Configuration;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure.Mapping;

/// <summary>Reads the answer of the domain info command.</summary>
internal static class InternetBsDomainReader
{
    /// <summary>Reads what the account holds for a domain.</summary>
    /// <param name="answer">The accepted answer.</param>
    /// <param name="name">The domain that was asked for.</param>
    /// <returns>The domain.</returns>
    /// <exception cref="InternetBsUnexpectedReplyException">The answer has no state word or a date that is not a
    /// date.</exception>
    public static InternetBsDomainInfo Read(InternetBsAnswer answer, InternetBsDomainName name)
    {
        var root = answer.Root;
        var state = InternetBsAnswer.Text(root, InternetBsMembers.DomainStatus)
            ?? throw answer.Unexpected("the domain has no status");
        var contacts = InternetBsAnswer.Member(root, InternetBsMembers.Contacts, JsonValueKind.Object) is { } held
            ? InternetBsContactFields.Read(held)
            : null;
        return new InternetBsDomainInfo(
            name,
            StateOf(state),
            InternetBsDates.Read(answer, InternetBsAnswer.Text(root, InternetBsMembers.ExpirationDate)),
            InternetBsAnswer.Text(root, InternetBsMembers.RegistrarLock) == InternetBsMembers.Enabled,
            InternetBsAnswer.Text(root, InternetBsMembers.AutoRenew) == InternetBsMembers.Yes,
            InternetBsAnswer.Text(root, InternetBsMembers.PrivateWhois) is { } privacy
                && privacy != InternetBsMembers.PrivacyDisabled,
            Nameservers(root),
            contacts,
            InternetBsAnswer.Text(root, InternetBsMembers.TransferAuthInfo) is { Length: > 0 } code ? code : null);
    }

    /// <summary>Reads the state word of a domain by exact name.</summary>
    /// <param name="word">The word.</param>
    /// <returns>Active for a registered domain, a transfer under way, or pending for any other word.</returns>
    public static InternetBsDomainState StateOf(string word)
    {
        return word switch
        {
            InternetBsMembers.Registered or InternetBsMembers.RegistrarLocked => InternetBsDomainState.Active,
            InternetBsMembers.PendingTransfer => InternetBsDomainState.PendingTransfer,
            _ => InternetBsDomainState.Pending,
        };
    }

    /// <summary>Reads the nameservers of a domain.</summary>
    /// <param name="root">The answer.</param>
    /// <returns>The host names, empty when the answer lists none.</returns>
    private static IReadOnlyList<string> Nameservers(JsonElement root)
    {
        if (InternetBsAnswer.Member(root, InternetBsMembers.Nameserver, JsonValueKind.Array) is not { } servers)
        {
            return [];
        }

        return servers.EnumerateArray()
            .Where(server => server.ValueKind == JsonValueKind.String)
            .Select(server => server.GetString() ?? string.Empty)
            .Where(server => server.Length > 0)
            .ToList();
    }
}
