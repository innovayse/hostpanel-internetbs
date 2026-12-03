namespace Innovayse.Hostpanel.Plugins.InternetBs.Domain;

/// <summary>The limits the plugin applies itself, so a bad input is refused before anything is sent.</summary>
internal static class InternetBsLimits
{
    /// <summary>The fewest years a registration or a renewal may cover.</summary>
    public const int MinYears = 1;

    /// <summary>
    /// The most years a registration or a renewal may cover. The availability check answers <c>maxregperiod</c>
    /// <c>10Y</c> for a .com name; a top level domain with a shorter limit is refused by Internet.bs itself.
    /// </summary>
    public const int MaxYears = 10;

    /// <summary>The years a transfer covers. The transfer command takes no period, so only one year is
    /// accepted.</summary>
    public const int TransferYears = 1;

    /// <summary>The most nameservers a domain may have.</summary>
    public const int MaxNameservers = 13;

    /// <summary>The longest domain name, in characters, without a trailing dot.</summary>
    public const int MaxNameLength = 253;

    /// <summary>The longest label of a domain name, in characters.</summary>
    public const int MaxLabelLength = 63;

    /// <summary>The longest API key or password the plugin sends, in characters.</summary>
    public const int MaxCredentialLength = 128;

    /// <summary>
    /// The most bytes of one answer the plugin reads. The price list is the longest answer (every top level domain with
    /// up to ten periods for each operation), well under this limit.
    /// </summary>
    public const int MaxResponseBytes = 8 * 1024 * 1024;

    /// <summary>The longest a whole call may take, from the request to the last byte of the answer.</summary>
    public static readonly TimeSpan ResponseDeadline = TimeSpan.FromSeconds(60);
}
