namespace Innovayse.Hostpanel.Plugins.InternetBs.Domain;

/// <summary>
/// The rules for the addresses of an e-mail forwarding rule. Internet.bs names a rule by its full source address
/// (<c>info@example.com</c>); the host may pass the mailbox name alone.
/// </summary>
internal static class InternetBsForwardingAddress
{
    /// <summary>The longest e-mail address, in characters.</summary>
    private const int MaxAddressLength = 254;

    /// <summary>Builds the full source address of a rule.</summary>
    /// <param name="source">The address or the mailbox name, as the host stores it.</param>
    /// <param name="domain">The domain the rule belongs to.</param>
    /// <returns>
    /// The address in lower case, or null when the mailbox name is empty or holds white space, a control character or a
    /// second <c>@</c>, or the address belongs to another domain.
    /// </returns>
    public static string? Source(string source, InternetBsDomainName domain)
    {
        var text = source.Trim().ToLowerInvariant();
        var at = text.IndexOf('@', StringComparison.Ordinal);
        var mailbox = at < 0 ? text : text[..at];
        if (at >= 0 && !string.Equals(text[(at + 1)..], domain.Name, StringComparison.Ordinal))
        {
            return null;
        }

        var address = mailbox + "@" + domain.Name;
        return IsMailbox(mailbox) && address.Length <= MaxAddressLength ? address : null;
    }

    /// <summary>Checks the destination of a rule.</summary>
    /// <param name="destination">The address mail is forwarded to.</param>
    /// <returns>The address trimmed, or null when it is not a mailbox at a domain name.</returns>
    public static string? Destination(string destination)
    {
        var text = destination.Trim();
        var at = text.LastIndexOf('@');
        if (at <= 0 || text.Length > MaxAddressLength)
        {
            return null;
        }

        return IsMailbox(text[..at]) && InternetBsDomainName.TryParse(text[(at + 1)..]) is not null ? text : null;
    }

    /// <summary>Tells whether a text can be the mailbox part of an address.</summary>
    /// <param name="mailbox">The text before the <c>@</c>.</param>
    /// <returns>True for a text with no white space, no control character and no <c>@</c>.</returns>
    private static bool IsMailbox(string mailbox)
    {
        return mailbox.Length > 0
            && !mailbox.Any(character => char.IsWhiteSpace(character) || char.IsControl(character) || character == '@');
    }
}
