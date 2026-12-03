using Hostpanel.Sdk.Plugins.Registrar;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Tests.Support;

/// <summary>One domain of the account a fake Internet.bs holds, in the words its domain info answers.</summary>
internal sealed class FakeDomain
{
    /// <summary>Gets or sets the state word, such as <c>REGISTERED</c> or <c>PENDING TRANSFER</c>.</summary>
    public string Status { get; set; } = "REGISTERED";

    /// <summary>Gets or sets the expiry, or null to answer <c>n/a</c>.</summary>
    public DateOnly? Expiration { get; set; } = new DateOnly(2027, 11, 12);

    /// <summary>Gets or sets a value indicating whether the registrar lock is on.</summary>
    public bool Locked { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether automatic renewal is on.</summary>
    public bool AutoRenew { get; set; }

    /// <summary>Gets or sets the privacy word: <c>FULL</c>, <c>PARTIAL</c> or <c>DISABLED</c>.</summary>
    public string Privacy { get; set; } = "DISABLED";

    /// <summary>Gets the nameservers.</summary>
    public List<string> Nameservers { get; } = ["ns1.example.net", "ns2.example.net"];

    /// <summary>Gets or sets the four contacts in the order registrant, admin, technical, billing, or null for
    /// none.</summary>
    public RegistrarContact[]? Contacts { get; set; } =
        [FakeContacts.Registrant, FakeContacts.Registrant, FakeContacts.Registrant, FakeContacts.Registrant];

    /// <summary>Gets or sets the authorization code. Made up.</summary>
    public string? AuthCode { get; set; } = "Fake(Auth)Code-01";

    /// <summary>Gets the DNS records, by full name.</summary>
    public List<FakeRecord> Records { get; } = [];

    /// <summary>Gets the forwarding rules: source address to destination address.</summary>
    public Dictionary<string, string> Forwards { get; } = new(StringComparer.Ordinal);
}
