using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain;
using Innovayse.Hostpanel.Plugins.InternetBs.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Tests.Domain;

/// <summary>The pure rules: the connection, names, nameservers, DNS names, forwarding addresses and contacts.</summary>
public sealed class InternetBsDomainRulesTests
{
    /// <summary>The zone the DNS rules are checked against.</summary>
    private static readonly InternetBsDomainName Zone = new("zone.example");

    /// <summary>The test mode picks the test host, and production the live host.</summary>
    [Fact]
    public void TryCreate_TestMode_PicksTheHostOfTheEnvironment()
    {
        Assert.Equal("testapi.internet.bs", InternetBsHarness.CheckedConnection(true).BaseUri.Host);
        Assert.Equal("api.internet.bs", InternetBsHarness.CheckedConnection(false).BaseUri.Host);
    }

    /// <summary>A saved address of the other environment, or of any other host, is refused.</summary>
    /// <param name="apiUrl">The saved address.</param>
    /// <param name="testMode">The saved test mode.</param>
    [Theory]
    [InlineData("https://api.internet.bs/", true)]
    [InlineData("https://testapi.internet.bs/", false)]
    [InlineData("http://api.internet.bs/", false)]
    [InlineData("https://api.internet.bs/Domain/Info", false)]
    [InlineData("https://api.internet.bs.example/", false)]
    public void TryCreate_AddressOfAnotherEnvironment_IsRefused(string apiUrl, bool testMode)
    {
        var connection = new RegistrarConnection(
            InternetBsHarness.ApiKey,
            InternetBsHarness.Password,
            apiUrl,
            null,
            testMode);

        Assert.Null(InternetBsConnection.TryCreate(connection));
    }

    /// <summary>A missing credential, or one with white space, is refused.</summary>
    /// <param name="key">The API key.</param>
    /// <param name="password">The password.</param>
    [Theory]
    [InlineData(null, "password")]
    [InlineData("key", null)]
    [InlineData("key", " ")]
    [InlineData("key with space", "password")]
    public void TryCreate_UnusableCredential_IsRefused(string? key, string? password)
    {
        Assert.Null(InternetBsConnection.TryCreate(new RegistrarConnection(key, password, null, null, false)));
    }

    /// <summary>The printed connection hides the key and the password.</summary>
    [Fact]
    public void Connection_Printed_HidesTheCredentials()
    {
        var printed = InternetBsHarness.CheckedConnection().ToString();

        Assert.DoesNotContain(InternetBsHarness.ApiKey, printed, StringComparison.Ordinal);
        Assert.DoesNotContain(InternetBsHarness.Password, printed, StringComparison.Ordinal);
    }

    /// <summary>A name is read in lower case without a trailing dot; anything that is not a host name is
    /// refused.</summary>
    [Fact]
    public void TryParse_Names_KeepOnlyHostNames()
    {
        Assert.Equal("example.com", InternetBsDomainName.TryParse(" Example.COM. ")?.Name);
        Assert.Equal("xn--bcher-kva.example", InternetBsDomainName.TryParse("xn--bcher-kva.example")?.Name);
        Assert.Null(InternetBsDomainName.TryParse("example"));
        Assert.Null(InternetBsDomainName.TryParse("-bad.example"));
        Assert.Null(InternetBsDomainName.TryParse("a&b=c.example"));
        Assert.Null(InternetBsDomainName.TryParse("bücher.example"));
        Assert.Null(InternetBsDomainName.TryParse(new string('a', 64) + ".example"));
    }

    /// <summary>Nameservers are normalized and compared as a set.</summary>
    [Fact]
    public void Nameservers_NormalizeAndCompare()
    {
        var normalized = InternetBsNameservers.Normalize(["NS1.Example.org.", "ns1.example.org", "ns2.example.org"]);

        Assert.Equal(new[] { "ns1.example.org", "ns2.example.org" }, normalized);
        Assert.Null(InternetBsNameservers.Normalize(["not a host"]));
        Assert.True(InternetBsNameservers.SameSet(["ns2.example.org", "NS1.example.org."], normalized ?? []));
    }

    /// <summary>The host of a record turns into the full name Internet.bs uses, and back.</summary>
    [Fact]
    public void DnsNames_RelativeAndFull_RoundTrip()
    {
        Assert.Equal("zone.example", InternetBsDnsRecords.FullName("@", Zone));
        Assert.Equal("www.zone.example", InternetBsDnsRecords.FullName("WWW", Zone));
        Assert.Equal("www.zone.example", InternetBsDnsRecords.FullName("www.zone.example.", Zone));
        Assert.Equal("*.zone.example", InternetBsDnsRecords.FullName("*", Zone));
        Assert.Null(InternetBsDnsRecords.FullName("bad host", Zone));
        Assert.Equal("@", InternetBsDnsRecords.HostOf("zone.example", Zone));
        Assert.Equal("mail", InternetBsDnsRecords.HostOf("mail.zone.example", Zone));
        Assert.Null(InternetBsDnsRecords.HostOf("other.example", Zone));
    }

    /// <summary>A mail record needs a priority and any other record must not have one.</summary>
    [Fact]
    public void CanWrite_Priority_BelongsToMailRecordsOnly()
    {
        var mail = new RegistrarDnsRecord(null, RegistrarDnsRecordType.Mx, "@", "mx.zone.example", 300, 10);
        var address = new RegistrarDnsRecord(null, RegistrarDnsRecordType.A, "@", "192.0.2.1", 300, null);

        Assert.True(InternetBsDnsRecords.CanWrite(mail));
        Assert.False(InternetBsDnsRecords.CanWrite(mail with { Priority = null }));
        Assert.True(InternetBsDnsRecords.CanWrite(address));
        Assert.False(InternetBsDnsRecords.CanWrite(address with { Priority = 5 }));
        Assert.False(InternetBsDnsRecords.CanWrite(address with { Type = RegistrarDnsRecordType.Srv }));
    }

    /// <summary>A forwarding source becomes a full address on the domain; another domain is refused.</summary>
    [Fact]
    public void ForwardingAddress_Source_BelongsToTheDomain()
    {
        Assert.Equal("info@zone.example", InternetBsForwardingAddress.Source("Info", Zone));
        Assert.Equal("info@zone.example", InternetBsForwardingAddress.Source("info@Zone.Example", Zone));
        Assert.Null(InternetBsForwardingAddress.Source("info@other.example", Zone));
        Assert.Null(InternetBsForwardingAddress.Source("in fo", Zone));
        Assert.Equal("owner@example.org", InternetBsForwardingAddress.Destination(" owner@example.org "));
        Assert.Null(InternetBsForwardingAddress.Destination("owner"));
    }

    /// <summary>Contacts compare equal when only the state is written differently, and differ on any other
    /// member.</summary>
    [Fact]
    public void ContactMatch_StateWrittenOut_StillTheSame()
    {
        var held = FakeContacts.Registrant with { State = "Written Out", Email = "REGISTRANT.PERSON@example.com" };

        Assert.True(InternetBsContactMatch.Same(FakeContacts.Registrant, held));
        Assert.False(InternetBsContactMatch.Same(FakeContacts.Registrant, held with { City = "Elsewhere" }));
    }

    /// <summary>A role without its own contact gets the registrant, and an incomplete contact is not
    /// complete.</summary>
    [Fact]
    public void RoleContacts_MissingRole_GetsTheRegistrant()
    {
        var contacts = InternetBsRoleContacts.Of(
            FakeContacts.Registrant,
            new RegistrarRoleContacts(FakeContacts.Other, null, null));

        Assert.Equal(FakeContacts.Other, contacts.Admin);
        Assert.Equal(FakeContacts.Registrant, contacts.Billing);
        Assert.True(contacts.IsComplete());
        Assert.False(InternetBsRoleContacts.Of(FakeContacts.Incomplete, RegistrarRoleContacts.None).IsComplete());
    }
}
